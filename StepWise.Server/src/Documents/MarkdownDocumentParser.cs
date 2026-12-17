using System.Globalization;
using System.Text;

using Markdig;
using Markdig.Extensions.EmphasisExtras;
using Markdig.Extensions.Tables;
using Markdig.Helpers;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

using StepWise.Prose.Model;

namespace StepWise.Documents;

public class MarkdownDocumentParser(Schema schema, Func<string, string>? resolveLink = null, Func<string, Guid?>? resolveImage = null)
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UsePipeTables()
        .UseEmphasisExtras(EmphasisExtraOptions.Strikethrough)
        .UseAutoLinks()
        .UsePreciseSourceLocation()
        .Build();

    public Node Parse(string markdown, Attrs? attrs = null) => schema.Node("doc", attrs, content:
        ConvertBlocks(Markdown.Parse(markdown, Pipeline), "doc", markdown));

    private List<Node> ConvertBlocks(ContainerBlock container, string parentType, string markdown)
    {
        List<Node> content = [];
        var match = schema.Nodes[parentType].ContentMatch;

        foreach (var block in container)
        {
            if (block is LinkReferenceDefinition or LinkReferenceDefinitionGroup) continue;

            var node = ConvertBlock(block, markdown);
            if (match.MatchType(node.Type) is null)
                node = LiteralParagraph(Source(block, markdown));

            content.Add(node);
            match = match.MatchType(node.Type)!;
        }

        if (content.Count == 0) content.Add(schema.Node("paragraph"));
        return content;
    }

    private Node ConvertBlock(Block block, string markdown) => block switch
    {
        ParagraphBlock paragraph => schema.Node("paragraph", content: ConvertInlines(paragraph.Inline, markdown)),
        HeadingBlock heading => schema.Node("heading", new() { ["level"] = heading.Level },
            ConvertInlines(heading.Inline, markdown)),
        CodeBlock code => ConvertCode(code),
        QuoteBlock quote => schema.Node("blockquote", content: ConvertBlocks(quote, "blockquote", markdown)),
        ListBlock list => schema.Node(list.IsOrdered ? "orderedList" : "bulletList",
            list.IsOrdered ? new() { ["start"] = int.Parse(list.OrderedStart!, CultureInfo.InvariantCulture) } : null,
            list.Cast<ListItemBlock>().Select(item => schema.Node("listItem", content:
                ConvertBlocks(item, "listItem", markdown))).ToList()),
        Table table => ConvertTable(table, markdown),
        _ => LiteralParagraph(Source(block, markdown))
    };

    private Node ConvertCode(CodeBlock block)
    {
        StringBuilder text = new();
        for (var index = 0; index < block.Lines.Count; index++)
        {
            var line = block.Lines.Lines[index];
            text.Append(line.Slice.ToString()).Append(line.NewLine.AsString());
        }

        var language = (block as FencedCodeBlock)?.Info;
        return schema.Node("codeBlock",
            string.IsNullOrEmpty(language) ? null : new() { ["language"] = language },
            Text(text.ToString(), []));
    }

    private Node ConvertTable(Table table, string markdown)
    {
        List<Node> rows = [];
        foreach (var row in table.Cast<TableRow>())
        {
            List<Node> cells = [];
            for (var column = 0; column < row.Count; column++)
            {
                var cell = (TableCell)row[column];
                var type = row.IsHeader ? "tableHeader" : "tableCell";
                var content = ConvertBlocks(cell, type, markdown);
                var alignment = table.ColumnDefinitions.ElementAtOrDefault(column)?.Alignment switch
                {
                    TableColumnAlign.Center => "center",
                    TableColumnAlign.Right => "right",
                    TableColumnAlign.Left => "left",
                    _ => null
                };
                cells.Add(schema.Node(type, new() { ["align"] = alignment }, content));
            }
            rows.Add(schema.Node("tableRow", content: cells));
        }
        return schema.Node("table", content: rows);
    }

    private List<Node> ConvertInlines(ContainerInline? container, string markdown, List<Mark>? marks = null)
    {
        List<Node> content = [];
        marks ??= [];

        for (var inline = container?.FirstChild; inline is not null; inline = inline.NextSibling)
        {
            switch (inline)
            {
                case LiteralInline literal:
                    content.AddRange(Text(literal.Content.ToString(), marks));
                    break;
                case HtmlEntityInline entity:
                    content.AddRange(Text(entity.Transcoded.ToString(), marks));
                    break;
                case LineBreakInline lineBreak:
                    content.AddRange(lineBreak.IsHard
                        ? [schema.Node("hardBreak", marks: marks)]
                        : Text(" ", marks));
                    break;
                case CodeInline code:
                    content.AddRange(Text(code.Content, schema.Mark("code").AddToSet(marks)));
                    break;
                case EmphasisInline emphasis:
                    var markType = (emphasis.DelimiterChar, emphasis.DelimiterCount) switch
                    {
                        ('*' or '_', 1) => "italic",
                        ('*' or '_', 2) => "bold",
                        ('~', 2) => "strike",
                        _ => null
                    };
                    content.AddRange(markType is null
                        ? LiteralInlines(Source(emphasis, markdown), marks)
                        : ConvertInlines(emphasis, markdown, schema.Mark(markType).AddToSet(marks)));
                    break;
                case LinkInline link:
                    var url = link.GetDynamicUrl?.Invoke() ?? link.Url;
                    if (link.IsImage)
                    {
                        var alt = string.Concat(ConvertInlines(link, markdown).Select(node =>
                            node.Type.Name switch
                            {
                                "hardBreak" => " ",
                                "swImage" => node.Attrs["alt"]!.GetValue<string>(),
                                _ => node.TextContent
                            }));
                        var isAltText = link.Parent?.FindParentOfType<LinkInline>().Any(parent => parent.IsImage) == true;
                        var fileId = url is null || isAltText ? null : resolveImage?.Invoke(url);
                        content.Add(schema.Node("swImage", new()
                        {
                            ["id"] = fileId?.ToString(),
                            ["src"] = fileId is null ? url : null,
                            ["alt"] = alt,
                            ["title"] = link.Title
                        }, marks: marks));
                    }
                    else
                    {
                        if (resolveLink is not null && url is not null) url = resolveLink(url);
                        content.AddRange(ConvertInlines(link, markdown,
                            schema.Mark("link", new() { ["href"] = url, ["title"] = link.Title }).AddToSet(marks)));
                    }
                    break;
                case AutolinkInline link:
                    content.AddRange(Text(link.Url, schema.Mark("link", new()
                    {
                        ["href"] = link.IsEmail ? $"mailto:{link.Url}" : link.Url
                    }).AddToSet(marks)));
                    break;
                case HtmlInline html:
                    content.AddRange(LiteralInlines(html.Tag, marks));
                    break;
                default:
                    content.AddRange(LiteralInlines(Source(inline, markdown), marks));
                    break;
            }
        }
        return MergeText(content);
    }

    private Node LiteralParagraph(string text) => schema.Node("paragraph", content: LiteralInlines(text, []));

    private List<Node> LiteralInlines(string text, List<Mark> marks)
    {
        List<Node> content = [];
        var lines = text.ReplaceLineEndings("\n").Split('\n');
        for (var index = 0; index < lines.Length; index++)
        {
            if (index > 0) content.Add(schema.Node("hardBreak", marks: marks));
            content.AddRange(Text(lines[index], marks));
        }
        return content;
    }

    private List<Node> Text(string text, List<Mark> marks) =>
        text.Length == 0 ? [] : [schema.Text(text, marks)];

    private static List<Node> MergeText(List<Node> content)
    {
        // ProseMirror 0.1.14 loses earlier text when it merges three adjacent text nodes.
        List<Node> merged = [];
        foreach (var node in content)
        {
            if (node is TextNode text && merged.LastOrDefault() is TextNode previous && previous.SameMarkup(text))
                merged[^1] = previous.WithText(previous.Text + text.Text);
            else
                merged.Add(node);
        }
        return merged;
    }

    private static string Source(MarkdownObject value, string markdown) =>
        markdown.Substring(value.Span.Start, value.Span.Length);
}
