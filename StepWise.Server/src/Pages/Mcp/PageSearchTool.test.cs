using StepWise.Dto;
using Xunit;

namespace StepWise.Pages.Mcp;

public class PageSearchToolTests {
    [Theory]
    [InlineData(" <b>Recovery</b> &amp;\n restart&nbsp; service ", "Recovery & restart service")]
    [InlineData("&lt;example&gt; &quot;quoted&quot;", "<example> \"quoted\"")]
    [InlineData("<b>Restart</b> when load < 10 and uptime > 5 minutes.", "Restart when load < 10 and uptime > 5 minutes.")]
    [InlineData("", "")]
    public void ToResult_Snippet_NormalizesTextAndPreservesPageFields(string snippet, string expected) {
        var page = Page(snippet);
        const string url = "https://ui.example/page-link";
        Assert.Equivalent(new PageSearchResult(page.PageId, page.Name, expected, url, true),
            PageSearchTool.ToResult(page, new Uri(url)), strict: true);
    }

    [Fact]
    public void ToResult_LongSnippet_CapsDecodedExcerptAt300Characters() {
        var result = PageSearchTool.ToResult(Page("<b>" + new string('a', 299) + "&amp;extra</b>"), new("https://ui.example"));
        Assert.Equal(new string('a', 299) + "&", result.Excerpt);
    }

    private static PageFtsDto Page(string text) => new() {
        PageId = Guid.CreateVersion7(), Name = "Recovery", OrgId = 7, WorkspaceId = 8,
        Text = text, IsRunbook = true,
    };
}
