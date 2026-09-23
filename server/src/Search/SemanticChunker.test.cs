using StepWise.Prose.Model;
using StepWise.Prose.TestBuilder;
using Xunit;
using Xunit.Abstractions;

using static StepWise.Prose.TestBuilder.Builder;

namespace StepWise.Search;

public class SemanticChunkerTests(ITestOutputHelper output)
{
    [Fact]
    public void Chunk_RepresentativeRunbook_ProducesTraceableTopLevelChunks()
    {
        var document = SemanticTestDocuments.CreateApiServiceRecoveryRunbook();
        var provider = SemanticEmbeddingProvider.CreateNomic();
        var chunks = new SemanticChunker(provider).Chunk(document);
        var expectedTopLevel = TopLevelText(document);

        Assert.Equal(expectedTopLevel.Count, chunks.Count);

        for (var index = 0; index < chunks.Count; index++)
        {
            var chunk = chunks[index];
            var expected = expectedTopLevel[index];

            output.WriteLine("[{0}, {1}) {2} tokens\n{3}\n", chunk.From, chunk.To, chunk.TokenCount, chunk.Text);
            Assert.Equal(expected.Text, chunk.Text);
            Assert.InRange(chunk.From, expected.From, expected.To);
            Assert.InRange(chunk.To, chunk.From + 1, expected.To);
            Assert.Equal(chunk.Text, document.TextBetween(chunk.From, chunk.To, "\n"));
            Assert.Equal(provider.CountDocumentTokens(chunk.Text), chunk.TokenCount);
            Assert.InRange(chunk.TokenCount, 1, provider.MaxTokens);
        }

        var tags = document.Tag();
        var title = Assert.Single(chunks, chunk => chunk.Text == "API Service Recovery");
        Assert.Equal(tags["titleStart"], title.From);
        Assert.Equal(tags["titleEnd"], title.To);

        var diagnostics = Assert.Single(chunks, chunk => chunk.Text.StartsWith("curl -fsS"));
        Assert.Equal(tags["diagnosticsStart"], diagnostics.From);
        Assert.Equal(tags["diagnosticsEnd"], diagnostics.To);
    }

    [Fact]
    public void Chunk_SmallBudget_SplitsNestedAndOversizedContentWithoutLosingText()
    {
        var document = doc(
            ul(
                li(
                    p("abcdef😀 alpha beta gamma delta epsilon"),
                    ul(
                        li(p("nested recovery step one")),
                        li(p("nested recovery step two"))))),
            p("oversized paragraph " + string.Join(' ', Enumerable.Repeat("service", 12))));
        var provider = SemanticEmbeddingProvider.CreateNomic(maxTokens: 8);
        var chunks = new SemanticChunker(provider).Chunk(document);

        Assert.NotEmpty(chunks);
        Assert.Equal(
            document.TextBetween(0, document.Content.Size, ""),
            string.Concat(chunks.Select(chunk => chunk.Text.Replace("\n", ""))));

        for (var index = 0; index < chunks.Count; index++)
        {
            var chunk = chunks[index];

            Assert.True(chunk.From < chunk.To);
            Assert.InRange(chunk.TokenCount, 1, provider.MaxTokens);
            Assert.Equal(chunk.Text, document.TextBetween(chunk.From, chunk.To, "\n"));
            Assert.False(char.IsLowSurrogate(chunk.Text[0]));
            Assert.False(char.IsHighSurrogate(chunk.Text[^1]));

            if (index > 0)
            {
                Assert.True(chunks[index - 1].To <= chunk.From);
            }
        }

        var tooSmall = new SemanticChunker(SemanticEmbeddingProvider.CreateNomic(maxTokens: 2));
        Assert.Throws<InvalidOperationException>(() => tooSmall.Chunk(doc(p("😀"))));
    }

    [Fact]
    public void Chunk_EmptyAndWhitespaceContent_ProducesNoChunks()
    {
        var chunker = new SemanticChunker(SemanticEmbeddingProvider.CreateNomic());

        Assert.Empty(chunker.Chunk(doc()));
        Assert.Empty(chunker.Chunk(doc(p("   \t"), p(br()))));
    }

    [Fact]
    public void CountTokens_KnownAndLongInputs_IncludesSpecialTokensWithoutTruncation()
    {
        var provider = SemanticEmbeddingProvider.CreateNomic();

        Assert.Equal(2, provider.CountTokens(""));
        Assert.Equal(4, provider.CountTokens("Hello world"));
        Assert.Equal(5, provider.CountTokens("API service recovery"));
        Assert.Equal(
            provider.CountTokens(provider.PrepareDocumentInput("API service recovery")),
            provider.CountDocumentTokens("API service recovery"));
        Assert.True(provider.CountDocumentTokens("API service recovery") > provider.CountTokens("API service recovery"));

        var longText = string.Join(' ', Enumerable.Repeat("service", provider.MaxTokens + 100));
        Assert.True(provider.CountTokens(longText) > provider.MaxTokens);
    }

    private static List<(string Text, int From, int To)> TopLevelText(Node document)
    {
        List<(string Text, int From, int To)> text = [];

        document.ForEach((node, offset, _) =>
        {
            var value = document.TextBetween(offset, offset + node.NodeSize, "\n");
            if (!string.IsNullOrWhiteSpace(value))
            {
                text.Add((value, offset, offset + node.NodeSize));
            }
        });

        return text;
    }
}
