using System.Text.Json;
using System.Text.Json.Nodes;
using StepWise.Documents;
using StepWise.Prose.Model;
using StepWise.Prose.Text.Json;
using Xunit;

namespace StepWise.Pages.Mcp;

public class PageReadToolTests {
    private static readonly Schema Schema = new(JsonSerializer.Deserialize<SchemaSpec>(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "lib", "schemas", "v0.json")), ProseJson.JsonOptions)!);

    [Fact]
    public void ProjectWorkflows_Runbook_PreservesProseOrderAndSourceWithExplicitPlaceholders() {
        var stepId = Guid.CreateVersion7().ToString();
        var document = Schema.Node("doc", content: new List<Node> {
            Paragraph("Before"),
            Schema.Node("swStep", new() {
                ["id"] = stepId,
                ["step"] = new JsonObject { ["name"] = "Restart service", ["key"] = "restart", ["id"] = stepId, ["task"] = "HiddenExecutionTask" },
            }, new List<Node> {
                Paragraph("Check health"),
                Schema.Node("blockquote", content: Paragraph("Nested instructions")),
                Schema.Node("workflowStep", new() { ["step-id"] = 42 }),
                Paragraph("Verify recovery"),
            }),
            Schema.Node("swStep", content: Paragraph("Unnamed step prose")),
            Paragraph("After"),
        });
        var original = document.ToJSON().ToJsonElement();

        var projected = PageReadTool.ProjectWorkflows(document);
        var content = new MarkdownDocumentSerializer().Serialize(projected);
        var readableText = new MarkdownDocumentParser(Schema).Parse(content).TextContent;

        projected.Check();
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(original.GetRawText()),
            JsonNode.Parse(document.ToJSON().ToJsonElement().GetRawText())));
        Assert.DoesNotContain("HiddenExecutionTask", content);
        Assert.DoesNotContain("sw-step", content);
        var expectedOrder = new[] {
            "Before", "Workflow step: Restart service; restart; " + stepId,
            "Check health", "Nested instructions", "Workflow step: 42", "Verify recovery",
            "Workflow step (execution details omitted)", "Unnamed step prose", "After",
        };
        var previous = -1;
        foreach (var text in expectedOrder) {
            var index = readableText.IndexOf(text, StringComparison.Ordinal);
            Assert.True(index > previous, $"Expected '{text}' after the preceding content. Markdown:\n{content}");
            previous = index;
        }
        Assert.Equal(3, content.Split("execution details omitted").Length - 1);
    }

    private static Node Paragraph(string text) => Schema.Node("paragraph", content: Schema.Text(text));
}
