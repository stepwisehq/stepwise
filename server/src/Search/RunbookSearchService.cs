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
using StepWise.Data.Extensions;
using StepWise.Prose.Model;
using StepWise.Dto;

namespace StepWise.Search;

public partial class RunbookSearchService(
    StepWiseDbContext db,
    ILogger<RunbookSearchService> logger,
    SemanticChunker? semanticChunker = null,
    NomicEmbeddingProfile? embeddingProfile = null,
    OpenAiEmbeddingClient? embeddingClient = null)
{
    private const int CandidateCount = 50;
    private const int ResultCount = 10;
    private const int RrfConstant = 60;
    private static readonly TimeSpan QueryEmbeddingTimeout = TimeSpan.FromSeconds(2);

    public async Task IndexAsync(
        Runbook runbook,
        Node? document = null,
        DocSnapshot? snapshot = null,
        CancellationToken cancellationToken = default) {

        await using var transaction = await db.Database.UseExistingOrNewTransaction();
        var documentOwner = await db.Docs
            .Where(doc => doc.Id == runbook.DocId)
            .Select(doc => new { doc.OrgId, doc.WorkspaceId })
            .SingleAsync(cancellationToken);

        string? text = null;
        List<Guid>? contributorIds = null;
        SemanticEmbedding? semanticEmbedding = null;

        if (document is not null) {
            if (snapshot is null) throw new ArgumentNullException(nameof(snapshot));
            text = document.TextBetween(0, document.NodeSize - 2, "\n");
            contributorIds = snapshot.ContributorIds;

            if (semanticChunker is not null && embeddingProfile is not null && embeddingClient is not null) {
                var chunks = semanticChunker.Chunk(document);
                var vectors = await embeddingClient.EmbedDocumentsAsync(
                    chunks.Select(chunk => embeddingProfile.PrepareDocumentInput(chunk.Text)).ToList(),
                    cancellationToken);
                var embeddingId = Guid.CreateVersion7();
                semanticEmbedding = new() {
                    Id = embeddingId,
                    OrgId = documentOwner.OrgId,
                    WorkspaceId = documentOwner.WorkspaceId,
                    DocumentId = snapshot.DocId,
                    IndexedSnapshotVersion = snapshot.Version,
                    Chunks = chunks.Select((chunk, ordinal) => new SemanticEmbeddingChunk {
                        EmbeddingId = embeddingId,
                        Ordinal = ordinal,
                        Text = chunk.Text,
                        FromPosition = chunk.From,
                        ToPosition = chunk.To,
                        Vector = new(vectors[ordinal]),
                    }).ToList(),
                };
            }
        }

        var fts = new RunbookFts {
            Name = runbook.Name,
            OrgId = runbook.OrgId,
            WorkspaceId = runbook.WorkspaceId,
            AuthorId = runbook.AuthorId,
            RunbookId = runbook.Id,
            DocString = text ?? "",
            ContributorIds = contributorIds ?? new(),
            RunbookCreatedAt = runbook.CreatedAt,
            RunbookUpdatedAt = runbook.UpdatedAt,
        };

        await db.RunbookFts
            .Upsert(fts)
            .On(f => f.RunbookId)
            .WhenMatched(f => new RunbookFts {
                Name = fts.Name,
                OrgId = fts.OrgId,
                WorkspaceId = fts.WorkspaceId,
                AuthorId = fts.AuthorId,
                RunbookId = fts.RunbookId,
                DocString =  text ?? f.DocString,
                ContributorIds = contributorIds ?? f.ContributorIds,
                RunbookCreatedAt = fts.RunbookCreatedAt,
                RunbookUpdatedAt = fts.RunbookUpdatedAt,
            }).RunAsync(cancellationToken);

        if (document is not null) {
            await db.SemanticEmbeddings
                .Where(embedding => embedding.DocumentId == runbook.DocId)
                .ExecuteDeleteAsync(cancellationToken);
            if (semanticEmbedding is not null) db.SemanticEmbeddings.Add(semanticEmbedding);
        } else {
            await db.SemanticEmbeddings
                .Where(embedding => embedding.DocumentId == runbook.DocId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(embedding => embedding.OrgId, documentOwner.OrgId)
                    .SetProperty(embedding => embedding.WorkspaceId, documentOwner.WorkspaceId),
                    cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);
        await (transaction?.CommitAsync(cancellationToken) ?? Task.CompletedTask);
    }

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
        if (embeddingProfile is null || embeddingClient is null) return [];

        var queryInput = embeddingProfile.PrepareQueryInput(search);
        if (embeddingProfile.CountTokens(queryInput) > embeddingProfile.MaxTokens) return [];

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
