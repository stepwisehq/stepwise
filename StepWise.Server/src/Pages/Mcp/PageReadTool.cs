using System.ComponentModel;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using StepWise.Data.Models;
using StepWise.Documents;
using StepWise.Dto;
using StepWise.Prose.Model;
using StepWise.Server;
using StepWise.Services;

namespace StepWise.Pages.Mcp;

public class PageReadTool(PageService pages, DocService docs, IOrgAccessor organization) {
    [McpServerTool(Name = "get_page", ReadOnly = true, UseStructuredContent = true)]
    [Description("Read the current published revision of an accessible StepWise page as Markdown, with publication metadata and a browser link. Runbook prose includes workflow-step placeholders; execution details are omitted. Unpublished pages cannot be read.")]
    public async Task<PageReadResponse> GetPage(
        [Description("The page ID returned by search_pages.")] Guid pageId,
        CancellationToken cancellationToken = default) {
        Page? page;
        try {
            page = await pages.Get(organization.Id, pageId, cancellationToken);
        } catch (UnauthorizedAccessException) {
            throw new McpException("The configured StepWise user does not have permission to read this page.");
        }

        if (page is null) throw new McpException("Page not found.");
        if (page.CurrentPublication is not { } publication)
            throw new McpException("Page has not been published.");

        var doc = await docs.GetDoc(publication.DocId, publication.DocVersion);
        var document = doc.MakeDoc(await docs.GetSchemaAsync("v0"));
        return new(page.Id, page.Name, pages.GetUrl(page.OrgId, page.WorkspaceId, page.Id).AbsoluteUri,
            page.WorkflowId is not null, new MarkdownDocumentSerializer().Serialize(ProjectWorkflows(document)),
            PagePublicationDto.FromEntity(publication));
    }

    internal static Node ProjectWorkflows(Node document) =>
        document.Type.Create(document.Attrs, ProjectContent(document), document.Marks);

    private static List<Node> ProjectContent(Node parent) {
        List<Node> content = [];
        foreach (var node in parent.Content.Content) {
            if (node.Type.Name is not ("swStep" or "workflowStep")) {
                content.Add(node.ChildCount == 0 ? node : node.Type.Create(node.Attrs, ProjectContent(node), node.Marks));
                continue;
            }

            var step = node.Attrs.GetValueOrDefault("step");
            var identifiers = new[] { step?["name"], step?["key"], node.Attrs.GetValueOrDefault("id"),
                step?["id"], node.Attrs.GetValueOrDefault("step-id") }
                .Select(value => value?.ToString()).Where(value => !string.IsNullOrWhiteSpace(value)).Distinct();
            var label = string.Join("; ", identifiers);
            var text = $"Workflow step{(label.Length == 0 ? "" : $": {label}")} (execution details omitted).";
            var schema = node.Type.Schema;
            content.Add(schema.Node("paragraph", content: schema.Text(text)));
            content.AddRange(ProjectContent(node));
        }
        return content;
    }
}

public record PageReadResponse(Guid Id, string Name, string Url, bool IsRunbook, string Content, PagePublicationDto Publication);
