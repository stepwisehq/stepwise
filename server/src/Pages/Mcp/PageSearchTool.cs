using System.ComponentModel;
using System.Net;
using System.Text.RegularExpressions;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using StepWise.Dto;
using StepWise.Server;
using StepWise.Services;

namespace StepWise.Pages.Mcp;

public partial class PageSearchTool(PageService pages, IOrgAccessor organization) {
    [McpServerTool(Name = "search_pages", ReadOnly = true, UseStructuredContent = true)]
    [Description("Search accessible StepWise pages, including runbooks with associated workflows. Returns up to ten ranked matches with plain-text excerpts and browser links.")]
    public async Task<PageSearchResponse> SearchPages(
        [Description("Text to search for in page titles and published content.")] string query,
        CancellationToken cancellationToken = default) {
        if (string.IsNullOrWhiteSpace(query))
            throw new McpException("Provide search text in query.");

        List<PageFtsDto> results;
        try {
            results = await pages.Search(organization.Id, query.Trim(), cancellationToken);
        }
        catch (UnauthorizedAccessException) {
            throw new McpException("The configured StepWise user does not have permission to search this organization.");
        }

        return new(results.Select(page => ToResult(page, pages.GetUrl(page.OrgId, page.WorkspaceId, page.PageId))).ToList());
    }

    internal static PageSearchResult ToResult(PageFtsDto page, Uri url) {
        var text = WebUtility.HtmlDecode(page.Text.Replace("<b>", "").Replace("</b>", ""));
        text = Whitespace().Replace(text, " ").Trim();
        var excerpt = text.Length <= 300 ? text : text[..300];
        return new(page.PageId, page.Name, excerpt, url.AbsoluteUri, page.IsRunbook);
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}

public record PageSearchResponse(List<PageSearchResult> Results);
public record PageSearchResult(Guid Id, string Name, string Excerpt, string Url, bool IsRunbook);
