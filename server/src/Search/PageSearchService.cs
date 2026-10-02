using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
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

public partial class PageSearchService(
    StepWiseDbContext db,
    ILogger<PageSearchService> logger,
    IOptions<SearchOptions> searchOptions,
    SemanticChunker? semanticChunker = null,
    NomicEmbeddingProfile? embeddingProfile = null,
    OpenAiEmbeddingClient? embeddingClient = null)
{
    private const int CandidateCount = 50;
    private const int ResultCount = 10;
    private const int RrfConstant = 60;
    private static readonly TimeSpan QueryEmbeddingTimeout = TimeSpan.FromSeconds(2);

    public async Task IndexAsync(
        Page page,
        Node? document = null,
        DocSnapshot? snapshot = null,
        CancellationToken cancellationToken = default) {

        await using var transaction = await db.Database.UseExistingOrNewTransaction();
        var documentOwner = await db.Docs
            .Where(doc => doc.Id == page.DocId)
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

        var fts = new PageFts {
            Name = page.Name,
            OrgId = page.OrgId,
            WorkspaceId = page.WorkspaceId,
            AuthorId = page.AuthorId,
            PageId = page.Id,
            DocString = text ?? "",
            ContributorIds = contributorIds ?? [],
            IndexedDocVersion = snapshot?.Version,
            IsRunbook = page.WorkflowId is not null,
            PageCreatedAt = page.CreatedAt,
            PageUpdatedAt = page.UpdatedAt,
        };

        var indexedDocVersion = snapshot?.Version;

        await db.PageFts
            .Upsert(fts)
            .On(f => f.PageId)
            .WhenMatched(f => new PageFts {
                Name = fts.Name,
                OrgId = fts.OrgId,
                WorkspaceId = fts.WorkspaceId,
                AuthorId = fts.AuthorId,
                PageId = fts.PageId,
                DocString =  text ?? f.DocString,
                ContributorIds = contributorIds ?? f.ContributorIds,
                IndexedDocVersion = indexedDocVersion ?? f.IndexedDocVersion,
                IsRunbook = fts.IsRunbook,
                PageCreatedAt = fts.PageCreatedAt,
                PageUpdatedAt = fts.PageUpdatedAt,
            }).RunAsync(cancellationToken);

        if (document is not null) {
            await db.SemanticEmbeddings
                .Where(embedding => embedding.DocumentId == page.DocId)
                .ExecuteDeleteAsync(cancellationToken);
            if (semanticEmbedding is not null) db.SemanticEmbeddings.Add(semanticEmbedding);
        } else {
            await db.SemanticEmbeddings
                .Where(embedding => embedding.DocumentId == page.DocId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(embedding => embedding.OrgId, documentOwner.OrgId)
                    .SetProperty(embedding => embedding.WorkspaceId, documentOwner.WorkspaceId),
                    cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);
        await (transaction?.CommitAsync(cancellationToken) ?? Task.CompletedTask);
    }

    public async Task<List<PageFtsDto>> SearchAsync(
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
        var fused = Fuse(fullTextCandidates, semanticCandidates, searchOptions.Value.MinSemanticSimilarity);
        var headlines = tsquery is null
            ? []
            : await GetHeadlinesAsync(tsquery, fused, cancellationToken);

        return fused.Select(result => new PageFtsDto
        {
            OrgId = result.Candidate.OrgId,
            WorkspaceId = result.Candidate.WorkspaceId,
            Name = result.Candidate.Name,
            PageId = result.Candidate.PageId,
            IsRunbook = result.Candidate.IsRunbook,
            Similarity = result.Similarity,
            Text = headlines.GetValueOrDefault(
                result.Candidate.PageId,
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
        var rows = await db.PageFts
            .AsNoTracking()
            .Where(row => row.OrgId == orgId && row.SearchVector!.Matches(tsquery))
            .OrderByDescending(row => row.SearchVector!.RankCoverDensity(tsquery))
            .ThenBy(row => row.PageId)
            .Take(CandidateCount)
            .Select(row => new
            {
                row.OrgId,
                row.WorkspaceId,
                row.Name,
                row.PageId,
                row.IsRunbook,
            })
            .ToListAsync(cancellationToken);

        return rows.Select(row => new SearchCandidate(
            row.PageId,
            row.OrgId,
            row.WorkspaceId,
            row.Name,
            IsRunbook: row.IsRunbook)).ToList();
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
            from page in db.Pages.AsNoTracking()
            where page.OrgId == orgId
            join embedding in db.SemanticEmbeddings.AsNoTracking()
                .Where(embedding => embedding.OrgId == orgId)
                on page.DocId equals embedding.DocumentId
            from chunk in db.SemanticEmbeddingChunks.AsNoTracking()
                .Where(chunk => chunk.EmbeddingId == embedding.Id)
                .OrderBy(chunk => chunk.Vector.CosineDistance(queryVector))
                .ThenBy(chunk => chunk.Ordinal)
                .Take(1)
            select new
            {
                page.Id,
                page.OrgId,
                page.WorkspaceId,
                page.Name,
                IsRunbook = page.WorkflowId != null,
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
            row.Text,
            row.IsRunbook,
            // Cosine similarity spans -1–1; clamp so an opposed vector can't surface as a negative match.
            Math.Max(0, 1 - row.Distance))).ToList();
    }

    private async Task<Dictionary<Guid, string>> GetHeadlinesAsync(
        NpgsqlTsQuery tsquery,
        List<FusedSearchCandidate> results,
        CancellationToken cancellationToken)
    {
        var fullTextIds = results
            .Where(result => result.FullTextRank is not null)
            .Select(result => result.Candidate.PageId)
            .ToList();
        if (fullTextIds.Count == 0) return [];

        return await db.PageFts
            .AsNoTracking()
            .Where(row => fullTextIds.Contains(row.PageId))
            .Select(row => new
            {
                row.PageId,
                Text = tsquery.GetResultHeadline(row.DocString),
            })
            .ToDictionaryAsync(row => row.PageId, row => row.Text, cancellationToken);
    }

    internal static List<FusedSearchCandidate> Fuse(
        IEnumerable<SearchCandidate> fullTextCandidates,
        IEnumerable<SearchCandidate> semanticCandidates,
        double minSemanticSimilarity = 0)
    {
        var fullTextRanks = RankUnique(fullTextCandidates);
        var semanticRanks = RankUnique(semanticCandidates);

        return fullTextRanks.Keys
            .Union(semanticRanks.Keys)
            .Select(pageId =>
            {
                var hasFullText = fullTextRanks.TryGetValue(pageId, out var fullText);
                var hasSemantic = semanticRanks.TryGetValue(pageId, out var semantic);
                var fullTextRank = hasFullText ? fullText!.Rank : (int?)null;
                var semanticRank = hasSemantic ? semantic!.Rank : (int?)null;
                var score = (fullTextRank is int ftsRank ? 1d / (RrfConstant + ftsRank) : 0) +
                    (semanticRank is int semanticPosition ? 1d / (RrfConstant + semanticPosition) : 0);

                return new FusedSearchCandidate(
                    hasFullText ? fullText!.Candidate : semantic!.Candidate,
                    hasSemantic ? semantic!.Candidate.SemanticText : null,
                    hasSemantic ? semantic!.Candidate.Similarity : null,
                    fullTextRank,
                    semanticRank,
                    score);
            })
            .Where(result => result.FullTextRank is not null || result.Similarity >= minSemanticSimilarity)
            .OrderByDescending(result => result.Score)
            .ThenBy(result => result.FullTextRank ?? int.MaxValue)
            .ThenBy(result => result.SemanticRank ?? int.MaxValue)
            .ThenBy(result => result.Candidate.PageId)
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
            if (!ranks.TryAdd(candidate.PageId, new(candidate, rank + 1))) continue;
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
        Message = "Semantic page search unavailable for organization {OrgId}; returning full-text results")]
    private static partial void LogSemanticFallback(ILogger logger, int orgId, Exception exception);
}

internal record SearchCandidate(
    Guid PageId,
    int OrgId,
    int WorkspaceId,
    string Name,
    string? SemanticText = null,
    bool IsRunbook = false,
    double? Similarity = null);

internal record RankedSearchCandidate(SearchCandidate Candidate, int Rank);

internal record FusedSearchCandidate(
    SearchCandidate Candidate,
    string? SemanticText,
    double? Similarity,
    int? FullTextRank,
    int? SemanticRank,
    double Score);
