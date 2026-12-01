using Polly.CircuitBreaker;
using System.ClientModel;
using Xunit;

namespace StepWise.Search;

public class PageSearchServiceTests
{
    [Fact]
    public void Fuse_OverlappingAndDuplicateCandidates_CombinesEachPageOnce()
    {
        var keywordOnly = Candidate(1);
        var hybrid = Candidate(2);
        var semanticOnly = Candidate(3, "semantic excerpt");

        var results = PageSearchService.Fuse(
            [keywordOnly, hybrid, hybrid],
            [hybrid with { SemanticText = "winning chunk" }, semanticOnly, hybrid]);

        Assert.Equal(
            [hybrid.PageId, keywordOnly.PageId, semanticOnly.PageId],
            results.Select(result => result.Candidate.PageId));
        Assert.Equal("winning chunk", results[0].SemanticText);
        Assert.Equal(2, results[0].FullTextRank);
        Assert.Equal(1, results[0].SemanticRank);
        Assert.Equal(3, results.Select(result => result.Candidate.PageId).Distinct().Count());
    }

    [Fact]
    public void Fuse_SemanticCandidates_CarrySimilarityAndKeywordOnlyHasNone()
    {
        var keywordOnly = Candidate(1);
        var hybrid = Candidate(2);

        var results = PageSearchService.Fuse(
            [keywordOnly, hybrid],
            [hybrid with { SemanticText = "chunk", Similarity = 0.82 }]);

        Assert.Equivalent(
            new[] {
                new { Candidate = new { hybrid.PageId }, Similarity = (double?)0.82 },
                new { Candidate = new { keywordOnly.PageId }, Similarity = (double?)null },
            },
            results);
    }

    [Fact]
    public void Fuse_LowSimilarity_DropsSemanticOnlyButKeepsKeywordMatches()
    {
        var keywordMatch = Candidate(1);
        var weakSemanticOnly = Candidate(2, "unrelated") with { Similarity = 0.52 };

        var results = PageSearchService.Fuse(
            [keywordMatch],
            [keywordMatch with { Similarity = 0.52 }, weakSemanticOnly],
            minSemanticSimilarity: 0.55);

        Assert.Equal([keywordMatch.PageId], results.Select(result => result.Candidate.PageId));
        Assert.Equal(0.52, results[0].Similarity);
    }

    [Fact]
    public void Fuse_EqualSingleListScores_PrefersFullTextThenPageId()
    {
        var lowerId = Candidate(1, "semantic");
        var higherId = Candidate(2);

        var results = PageSearchService.Fuse([higherId], [lowerId]);

        Assert.Equal([higherId.PageId, lowerId.PageId], results.Select(result => result.Candidate.PageId));
    }

    [Fact]
    public void Fuse_FullTextOnly_ReturnsFirstTenInRankOrder()
    {
        var candidates = Enumerable.Range(1, 12).Select(index => Candidate(index)).ToList();

        var results = PageSearchService.Fuse(candidates, []);

        Assert.Equal(candidates.Take(10).Select(candidate => candidate.PageId),
            results.Select(result => result.Candidate.PageId));
        Assert.All(results, result => Assert.Null(result.SemanticRank));
    }

    [Fact]
    public void CreateSemanticPreview_UnsafeLongText_EncodesAfterTruncating()
    {
        var text = "<script>" + new string('a', 300);

        var preview = PageSearchService.CreateSemanticPreview(text);

        Assert.DoesNotContain("<script>", preview);
        Assert.StartsWith("&lt;script&gt;", preview);
        Assert.EndsWith("&#x2026;", preview);
    }

    [Fact]
    public void PrepareQueryInput_UsesQueryPrefixWithinCompleteTokenCount()
    {
        var provider = NomicEmbeddingProfile.Create();

        var prepared = provider.PrepareQueryInput("recover the API");

        Assert.Equal("search_query: recover the API", prepared);
        Assert.True(provider.CountTokens(prepared) > provider.CountTokens("recover the API"));
        Assert.True(provider.CountTokens(prepared) <= provider.MaxTokens);
    }

    [Fact]
    public void ShouldFallBackToFullText_OpenCircuit_ReturnsTrue()
    {
        Assert.True(PageSearchService.ShouldFallBackToFullText(new BrokenCircuitException()));
    }

    [Fact]
    public void ShouldFallBackToFullText_OpenAiHttpFailure_ReturnsTrue()
    {
        Assert.True(PageSearchService.ShouldFallBackToFullText(new ClientResultException("TEI failed")));
    }

    private static SearchCandidate Candidate(int id, string? semanticText = null) => new(
        new Guid(id, 0, 0, new byte[8]),
        OrgId: 1,
        WorkspaceId: 1,
        Name: $"Page {id}",
        SemanticText: semanticText,
        Similarity: semanticText is null ? null : 0.9);
}
