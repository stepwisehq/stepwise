using Polly.CircuitBreaker;
using StepWise.Search;
using System.ClientModel;
using Xunit;

namespace StepWise.Services;

public class RunbookSearchServiceTests
{
    [Fact]
    public void Fuse_OverlappingAndDuplicateCandidates_CombinesEachRunbookOnce()
    {
        var keywordOnly = Candidate(1);
        var hybrid = Candidate(2);
        var semanticOnly = Candidate(3, "semantic excerpt");

        var results = RunbookSearchService.Fuse(
            [keywordOnly, hybrid, hybrid],
            [hybrid with { SemanticText = "winning chunk" }, semanticOnly, hybrid]);

        Assert.Equal(
            [hybrid.RunbookId, keywordOnly.RunbookId, semanticOnly.RunbookId],
            results.Select(result => result.Candidate.RunbookId));
        Assert.Equal("winning chunk", results[0].SemanticText);
        Assert.Equal(2, results[0].FullTextRank);
        Assert.Equal(1, results[0].SemanticRank);
        Assert.Equal(3, results.Select(result => result.Candidate.RunbookId).Distinct().Count());
    }

    [Fact]
    public void Fuse_EqualSingleListScores_PrefersFullTextThenRunbookId()
    {
        var lowerId = Candidate(1, "semantic");
        var higherId = Candidate(2);

        var results = RunbookSearchService.Fuse([higherId], [lowerId]);

        Assert.Equal([higherId.RunbookId, lowerId.RunbookId], results.Select(result => result.Candidate.RunbookId));
    }

    [Fact]
    public void Fuse_FullTextOnly_ReturnsFirstTenInRankOrder()
    {
        var candidates = Enumerable.Range(1, 12).Select(index => Candidate(index)).ToList();

        var results = RunbookSearchService.Fuse(candidates, []);

        Assert.Equal(candidates.Take(10).Select(candidate => candidate.RunbookId),
            results.Select(result => result.Candidate.RunbookId));
        Assert.All(results, result => Assert.Null(result.SemanticRank));
    }

    [Fact]
    public void CreateSemanticPreview_UnsafeLongText_EncodesAfterTruncating()
    {
        var text = "<script>" + new string('a', 300);

        var preview = RunbookSearchService.CreateSemanticPreview(text);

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
        Assert.True(RunbookSearchService.ShouldFallBackToFullText(new BrokenCircuitException()));
    }

    [Fact]
    public void ShouldFallBackToFullText_OpenAiHttpFailure_ReturnsTrue()
    {
        Assert.True(RunbookSearchService.ShouldFallBackToFullText(new ClientResultException("TEI failed")));
    }

    private static SearchCandidate Candidate(int id, string? semanticText = null) => new(
        new Guid(id, 0, 0, new byte[8]),
        OrgId: 1,
        WorkspaceId: 1,
        Name: $"Runbook {id}",
        SemanticText: semanticText);
}
