using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;
using Pgvector;
using Pgvector.EntityFrameworkCore;
using Polly;
using System.ClientModel;
using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.Search;

namespace StepWise.Services;

public partial class RunbookSearchService(
    StepWiseDbContext db,
    NomicEmbeddingProfile embeddingProvider,
    OpenAiEmbeddingClient embeddingClient,
    ILogger<RunbookSearchService> logger)
{
    private const int CandidateCount = 50;
    private const int ResultCount = 10;
    private const int RrfConstant = 60;
    private static readonly TimeSpan QueryEmbeddingTimeout = TimeSpan.FromSeconds(2);

    public async Task<List<RunbookFtsDto>> SearchAsync(
        int orgId,
        string search,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(search)) return [];

        var tsquery = await CreateTsQueryAsync(search, cancellationToken);
        var fullTextCandidates = tsquery is null
            ? []
            : await GetFullTextCandidatesAsync(orgId, tsquery, cancellationToken);

        var semanticCandidates = await GetSemanticCandidatesAsync(orgId, search, cancellationToken);
        var fused = Fuse(fullTextCandidates, semanticCandidates);
        var headlines = tsquery is null
            ? []
            : await GetHeadlinesAsync(tsquery, fused, cancellationToken);

        return fused.Select(result => new RunbookFtsDto
        {
            OrgId = result.Candidate.OrgId,
            WorkspaceId = result.Candidate.WorkspaceId,
            Name = result.Candidate.Name,
            RunbookId = result.Candidate.RunbookId,
            Text = headlines.GetValueOrDefault(
                result.Candidate.RunbookId,
                CreateSemanticPreview(result.SemanticText)),
        }).ToList();
    }

    private async Task<NpgsqlTsQuery?> CreateTsQueryAsync(
        string search,
        CancellationToken cancellationToken)
    {
        try
        {
            return await db.Database.SqlQuery<NpgsqlTsQuery>($@"
                SELECT (ts_rewrite(
                    (websearch_to_tsquery('english', {search})::text || ':*')::tsquery,
                    replace(
                        'SELECT target,substitute from fts_rewrites WHERE QUERY::tsquery @> target',
                        'QUERY',
                        quote_literal(websearch_to_tsquery('english', {search})::text || ':*'))
                ))::tsquery AS ""Value""
            ").SingleAsync(cancellationToken);
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.SyntaxError)
        {
            return null;
        }
    }

    private async Task<List<SearchCandidate>> GetFullTextCandidatesAsync(
        int orgId,
        NpgsqlTsQuery tsquery,
        CancellationToken cancellationToken)
    {
        var rows = await db.RunbookFts
            .AsNoTracking()
            .Where(row => row.OrgId == orgId && row.SearchVector!.Matches(tsquery))
            .OrderByDescending(row => row.SearchVector!.RankCoverDensity(tsquery))
            .ThenBy(row => row.RunbookId)
            .Take(CandidateCount)
            .Select(row => new
            {
                row.OrgId,
                row.WorkspaceId,
                row.Name,
                row.RunbookId,
            })
            .ToListAsync(cancellationToken);

        return rows.Select(row => new SearchCandidate(
            row.RunbookId,
            row.OrgId,
            row.WorkspaceId,
            row.Name)).ToList();
    }

    private async Task<List<SearchCandidate>> GetSemanticCandidatesAsync(
        int orgId,
        string search,
        CancellationToken cancellationToken)
    {
        var queryInput = embeddingProvider.PrepareQueryInput(search);
        if (embeddingProvider.CountTokens(queryInput) > embeddingProvider.MaxTokens) return [];

        Vector queryVector;
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(QueryEmbeddingTimeout);
            queryVector = new(await embeddingClient.EmbedQueryAsync(queryInput, timeout.Token));
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            LogSemanticFallback(logger, orgId, exception);
            return [];
        }
        catch (Exception exception) when (ShouldFallBackToFullText(exception))
        {
            LogSemanticFallback(logger, orgId, exception);
            return [];
        }

        var rows = await (
            from runbook in db.Runbooks.AsNoTracking()
            where runbook.OrgId == orgId
            join embedding in db.SemanticEmbeddings.AsNoTracking()
                .Where(embedding => embedding.OrgId == orgId)
                on runbook.DocId equals embedding.DocumentId
            from chunk in db.SemanticEmbeddingChunks.AsNoTracking()
                .Where(chunk => chunk.EmbeddingId == embedding.Id)
                .OrderBy(chunk => chunk.Vector.CosineDistance(queryVector))
                .ThenBy(chunk => chunk.Ordinal)
                .Take(1)
            select new
            {
                runbook.Id,
                runbook.OrgId,
                runbook.WorkspaceId,
                runbook.Name,
                chunk.Text,
                Distance = chunk.Vector.CosineDistance(queryVector),
            })
            .OrderBy(row => row.Distance)
            .ThenBy(row => row.Id)
            .Take(CandidateCount)
            .ToListAsync(cancellationToken);

        return rows.Select(row => new SearchCandidate(
            row.Id,
            row.OrgId,
            row.WorkspaceId,
            row.Name,
            row.Text)).ToList();
    }

    private async Task<Dictionary<Guid, string>> GetHeadlinesAsync(
        NpgsqlTsQuery tsquery,
        List<FusedSearchCandidate> results,
        CancellationToken cancellationToken)
    {
        var fullTextIds = results
            .Where(result => result.FullTextRank is not null)
            .Select(result => result.Candidate.RunbookId)
            .ToList();
        if (fullTextIds.Count == 0) return [];

        return await db.RunbookFts
            .AsNoTracking()
            .Where(row => fullTextIds.Contains(row.RunbookId))
            .Select(row => new
            {
                row.RunbookId,
                Text = tsquery.GetResultHeadline(row.DocString),
            })
            .ToDictionaryAsync(row => row.RunbookId, row => row.Text, cancellationToken);
    }

    internal static List<FusedSearchCandidate> Fuse(
        IEnumerable<SearchCandidate> fullTextCandidates,
        IEnumerable<SearchCandidate> semanticCandidates)
    {
        var fullTextRanks = RankUnique(fullTextCandidates);
        var semanticRanks = RankUnique(semanticCandidates);

        return fullTextRanks.Keys
            .Union(semanticRanks.Keys)
            .Select(runbookId =>
            {
                var hasFullText = fullTextRanks.TryGetValue(runbookId, out var fullText);
                var hasSemantic = semanticRanks.TryGetValue(runbookId, out var semantic);
                var fullTextRank = hasFullText ? fullText!.Rank : (int?)null;
                var semanticRank = hasSemantic ? semantic!.Rank : (int?)null;
                var score = (fullTextRank is int ftsRank ? 1d / (RrfConstant + ftsRank) : 0) +
                    (semanticRank is int semanticPosition ? 1d / (RrfConstant + semanticPosition) : 0);

                return new FusedSearchCandidate(
                    hasFullText ? fullText!.Candidate : semantic!.Candidate,
                    hasSemantic ? semantic!.Candidate.SemanticText : null,
                    fullTextRank,
                    semanticRank,
                    score);
            })
            .OrderByDescending(result => result.Score)
            .ThenBy(result => result.FullTextRank ?? int.MaxValue)
            .ThenBy(result => result.SemanticRank ?? int.MaxValue)
            .ThenBy(result => result.Candidate.RunbookId)
            .Take(ResultCount)
            .ToList();
    }

    private static Dictionary<Guid, RankedSearchCandidate> RankUnique(
        IEnumerable<SearchCandidate> candidates)
    {
        Dictionary<Guid, RankedSearchCandidate> ranks = [];
        var rank = 0;
        foreach (var candidate in candidates)
        {
            if (!ranks.TryAdd(candidate.RunbookId, new(candidate, rank + 1))) continue;
            rank++;
        }

        return ranks;
    }

    internal static string CreateSemanticPreview(string? text)
    {
        if (text is null) return "";
        var excerpt = text.Length > 300 ? text[..300] + "…" : text;
        return HtmlEncoder.Default.Encode(excerpt);
    }

    internal static bool ShouldFallBackToFullText(Exception exception) =>
        exception is HttpRequestException or ClientResultException or InvalidDataException or JsonException or ExecutionRejectedException;

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Semantic runbook search unavailable for organization {OrgId}; returning full-text results")]
    private static partial void LogSemanticFallback(ILogger logger, int orgId, Exception exception);
}

internal record SearchCandidate(
    Guid RunbookId,
    int OrgId,
    int WorkspaceId,
    string Name,
    string? SemanticText = null);

internal record RankedSearchCandidate(SearchCandidate Candidate, int Rank);

internal record FusedSearchCandidate(
    SearchCandidate Candidate,
    string? SemanticText,
    int? FullTextRank,
    int? SemanticRank,
    double Score);
