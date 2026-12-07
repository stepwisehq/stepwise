using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

using Markdig;
using Markdig.Extensions.EmphasisExtras;
using Markdig.Extensions.Tables;
using Markdig.Helpers;
using Markdig.Renderers.Normalize;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

using StepWise.Prose.Model;

namespace StepWise.Documents;

public class MarkdownDocumentSerializer
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UsePipeTables()
        .UseEmphasisExtras(EmphasisExtraOptions.Strikethrough)
        .Build();

    public string Serialize(Node document, Func<string, string?>? resolveImageUrl = null)
    {
        if (document.Type.Name != "doc") throw Unsupported("node", document.Type.Name);

        AngleSharpDocumentHtmlWriter html = new(resolveImageUrl);
        MarkdownDocument markdown = new();
        AddBlocks(markdown, document, html);

        using StringWriter writer = new(CultureInfo.InvariantCulture) { NewLine = "\n" };
        NormalizeRenderer renderer = new(writer);
        Pipeline.Setup(renderer);
        renderer.ObjectRenderers.Replace<Markdig.Renderers.Normalize.Inlines.LinkInlineRenderer>(new LinkRenderer());
        renderer.ObjectRenderers.Replace<Markdig.Renderers.Normalize.Inlines.CodeInlineRenderer>(new CodeSpanRenderer());
        renderer.ObjectRenderers.Replace<HtmlBlockRenderer>(new HtmlRenderer());
        renderer.Render(markdown);

        var result = writer.ToString().ReplaceLineEndings("\n").TrimEnd('\n');
        return result.Length == 0 ? "" : result + "\n";
    }

    private static void AddBlocks(ContainerBlock container, Node parent, AngleSharpDocumentHtmlWriter html)
    {
        foreach (var node in parent.Content.Content)
        {
            if (node.Type.Name is "metaData" or "keyValue") continue;
            if (node.Type.Name == "paragraph" && node.ChildCount == 0) continue;
            var block = ConvertBlock(node, html);
            if (block is ListBlock list && container.LastOrDefault() is ListBlock previous && list.IsOrdered == previous.IsOrdered)
            {
                // CommonMark combines neighboring lists with the same marker, even across blank lines.
                if (list.IsOrdered) list.OrderedDelimiter = previous.OrderedDelimiter == '.' ? ')' : '.';
                else list.BulletType = previous.BulletType == '-' ? '+' : '-';
            }
            container.Add(block);
        }
    }

    private static Block ConvertBlock(Node node, AngleSharpDocumentHtmlWriter html)
    {
        switch (node.Type.Name)
        {
            // A lone <br> is an HTML block in CommonMark, so break-only paragraphs need their wrapper.
            case "paragraph" when Alignment(node) == "left" && node.Content.Content.Any(child => child.Type.Name != "hardBreak"):
            case "heading" when Alignment(node) == "left":
                LeafBlock block = node.Type.Name == "heading"
                    ? new HeadingBlock(null!) { Level = (int)Number(node, "level", 1) }
                    : new ParagraphBlock();
                block.Inline = ConvertInlines(node.Content.Content, html);
                return block;
            case "codeBlock":
                var text = node.TextContent.ReplaceLineEndings("\n");
                var language = Attribute(node, "language");
                var fenceChar = language?.Contains('`') == true ? '~' : '`';
                var fenceLength = Math.Max(3, LongestRun(text, fenceChar) + 1);
                return new FencedCodeBlock(null!)
                {
                    FencedChar = fenceChar,
                    OpeningFencedCharCount = fenceLength,
                    ClosingFencedCharCount = fenceLength,
                    Info = language,
                    Lines = Lines(text.EndsWith('\n') ? text[..^1] : text, includeEmpty: text.Length > 0)
                };
            case "blockquote":
                QuoteBlock quote = new(null) { QuoteChar = '>' };
                AddBlocks(quote, node, html);
                return quote;
            case "bulletList":
            case "orderedList" when Attribute(node, "type") is null or "1":
                ListBlock list = new(null!)
                {
                    IsOrdered = node.Type.Name == "orderedList",
                    BulletType = node.Type.Name == "orderedList" ? '1' : '-',
                    OrderedDelimiter = '.',
                    OrderedStart = Number(node, "start", 1).ToString(CultureInfo.InvariantCulture),
                    IsLoose = node.Content.Content.Any(item => item.Content.Content.Count(child => child.Type.Name == "paragraph") > 1)
                };
                foreach (var item in node.Content.Content)
                {
                    ListItemBlock listItem = new(null!);
                    AddBlocks(listItem, item, html);
                    list.Add(listItem);
                }
                return list;
            case "table" when IsSimpleTable(node):
                return ConvertTable(node, html);
            default:
                return new HtmlBlock(null) { Lines = Lines(html.Write(node)) };
        }
    }

    private static Table ConvertTable(Node node, AngleSharpDocumentHtmlWriter html)
    {
        // A null parser keeps the normalizer from escaping already-escaped cell text a second time.
        Table table = new(null);
        foreach (var cell in node.Child(0).Content.Content)
            table.ColumnDefinitions.Add(new() { Alignment = CellAlignment(cell) switch
            {
                "center" => TableColumnAlign.Center,
                "right" => TableColumnAlign.Right,
                "left" => TableColumnAlign.Left,
                _ => null
            } });

        for (var rowIndex = 0; rowIndex < node.ChildCount; rowIndex++)
        {
            TableRow row = new() { IsHeader = rowIndex == 0 };
            foreach (var cell in node.Child(rowIndex).Content.Content)
            {
                TableCell tableCell = new(null);
                tableCell.Add(new ParagraphBlock { Inline = ConvertInlines(cell.Child(0).Content.Content, html, inTable: true) });
                row.Add(tableCell);
            }
            table.Add(row);
        }
        return table;
    }

    private static bool IsSimpleTable(Node table)
    {
        var columns = table.Child(0).ChildCount;
        if (columns == 0) return false;

        for (var rowIndex = 0; rowIndex < table.ChildCount; rowIndex++)
        {
            var row = table.Child(rowIndex);
            if (row.ChildCount != columns) return false;
            for (var column = 0; column < columns; column++)
            {
                var cell = row.Child(column);
                if (cell.Type.Name != (rowIndex == 0 ? "tableHeader" : "tableCell") ||
                    Number(cell, "colspan", 1) != 1 || Number(cell, "rowspan", 1) != 1 ||
                    cell.Attrs["colwidth"] is not null || cell.ChildCount != 1 ||
                    cell.Child(0).Type.Name != "paragraph") return false;

                var paragraph = cell.Child(0);
                if (paragraph.Content.Content.Any(child => child.Type.Name == "hardBreak" || child.TextContent.IndexOfAny(['\r', '\n']) >= 0) ||
                    CellAlignment(cell) is not (null or "left" or "center" or "right") ||
                    CellAlignment(cell) != CellAlignment(table.Child(0).Child(column))) return false;
            }
        }
        return true;
    }

    private static ContainerInline ConvertInlines(List<Node> nodes, AngleSharpDocumentHtmlWriter html, int depth = 0,
        bool inTable = false, char before = '\n', char after = '\n')
    {
        ContainerInline result = new();
        foreach (var (start, count, mark) in InlineGroups(nodes, depth))
        {
            var group = nodes.GetRange(start, count);
            var previous = start == 0 ? before : Boundary(nodes[start - 1], last: true);
            var next = start + count == nodes.Count ? after : Boundary(nodes[start + count], last: false);
            if (mark is not null)
            {
                var adjacentEmphasis = AdjacentEmphasis(nodes, start - 1, depth) || AdjacentEmphasis(nodes, start + count, depth);
                result.AppendChild(ConvertMarkedGroup(group, mark, html, depth, inTable, previous, next, adjacentEmphasis));
                continue;
            }

            for (var index = start; index < start + count; index++)
            {
                var atStart = index == 0 ? before == '\n' : Boundary(nodes[index - 1], last: true) == '\n';
                var atEnd = index == nodes.Count - 1 ? after == '\n' : Boundary(nodes[index + 1], last: false) == '\n';
                result.AppendChild(ConvertInline(nodes[index], html, inTable, atStart, atEnd));
            }
        }
        return result;
    }

    private static Inline ConvertMarkedGroup(List<Node> group, Mark mark, AngleSharpDocumentHtmlWriter html,
        int depth, bool inTable, char before, char after, bool adjacentEmphasis)
    {
        if (mark.Type.Name == "code")
        {
            var text = string.Concat(group.Select(node => node.TextContent)).ReplaceLineEndings("\n");
            return text.Contains('\n') || group.Any(node => node.Type.Name != "text")
                ? CreateHtmlInline(html.WriteInlines(group, depth), inTable)
                : new CodeInline(inTable ? text.Replace("|", "\\|") : text) { Delimiter = '`' };
        }

        if (!CanUseMarkdownMark(mark, group, before, after, adjacentEmphasis))
            return CreateHtmlInline(html.WriteInlines(group, depth), inTable);

        ContainerInline wrapper = mark.Type.Name == "link"
            ? new LinkInline { Url = mark.Attrs["href"]?.GetValue<string>() ?? "", Title = mark.Attrs["title"]?.GetValue<string>() }
            : new EmphasisInline { DelimiterChar = mark.Type.Name == "strike" ? '~' : '*', DelimiterCount = mark.Type.Name == "italic" ? 1 : 2 };
        ConvertInlines(group, html, depth + 1, inTable, before, after).TransferChildrenTo(wrapper);
        return wrapper;
    }

    private static bool CanUseMarkdownMark(Mark mark, List<Node> group, char before, char after, bool adjacentEmphasis) => mark.Type.Name switch
    {
        "link" => true,
        "bold" or "italic" or "strike" => CanUseEmphasis(group, before, after) && !adjacentEmphasis,
        "underline" or "superscript" or "subscript" or "highlight" => false,
        _ => throw Unsupported("mark", mark.Type.Name)
    };

    private static Inline ConvertInline(Node node, AngleSharpDocumentHtmlWriter html, bool inTable, bool atStart, bool atEnd)
    {
        switch (node.Type.Name)
        {
            case "text":
                return new LiteralInline(EscapeText(node.Text!, atStart, atEnd));
            case "hardBreak":
                return atEnd ? CreateHtmlInline(html.Write(node), inTable)
                    : new LineBreakInline { IsHard = true, IsBackslash = true };
            case "swImage":
                var source = html.ResolveImageSource(node);
                if (source is null || Number(node, "width", 100) != 100)
                {
                    var content = html.WriteImage(node, source);
                    return CreateHtmlInline(content, inTable);
                }
                LinkInline image = new() { IsImage = true, Url = source, Title = Attribute(node, "title") };
                image.AppendChild(new LiteralInline(EscapeText(Attribute(node, "alt") ?? "")));
                return image;
            default:
                throw Unsupported("node", node.Type.Name);
        }
    }

    private static HtmlInline CreateHtmlInline(string content, bool inTable) =>
        new(inTable ? content.Replace("|", "&#124;") : content);

    private static bool CanUseEmphasis(List<Node> nodes, char before, char after)
    {
        var first = Boundary(nodes[0], last: false);
        var last = Boundary(nodes[^1], last: true);
        return !char.IsWhiteSpace(first) && !char.IsWhiteSpace(last) &&
            (!IsPunctuation(first) || char.IsWhiteSpace(before) || IsPunctuation(before)) &&
            (!IsPunctuation(last) || char.IsWhiteSpace(after) || IsPunctuation(after));
    }

    private static bool IsPunctuation(char value) => char.IsPunctuation(value) || char.IsSymbol(value);
    private static char Boundary(Node node, bool last) => node.Type.Name switch
    {
        "text" => last ? node.Text![^1] : node.Text![0],
        "hardBreak" => '\n',
        _ => 'x'
    };

    private static bool AdjacentEmphasis(List<Node> nodes, int index, int depth) =>
        index >= 0 && index < nodes.Count && nodes[index].Marks.ElementAtOrDefault(depth)?.Type.Name is "bold" or "italic" or "strike";

    private static string EscapeText(string text, bool atStart = false, bool atEnd = false)
    {
        StringBuilder escaped = new();
        text = text.ReplaceLineEndings("\n");
        var leadingSpaces = text.Length - text.TrimStart(' ').Length;
        var trailingSpaces = text.TrimEnd(' ').Length;
        for (var index = 0; index < text.Length; index++)
        {
            var character = text[index];
            escaped.Append(character switch
            {
                '&' => "&amp;",
                '<' => "&lt;",
                '>' => "&gt;",
                ':' when index + 2 < text.Length && text[index + 1] == '/' && text[index + 2] == '/' => "&#58;",
                '@' => "&#64;",
                '.' when index >= 3 && text[..index].EndsWith("www", StringComparison.OrdinalIgnoreCase) => "&#46;",
                '.' or ')' when index > 0 && char.IsDigit(text[index - 1]) => "\\" + character,
                '\n' => "&#10;",
                '\t' => "&#9;",
                ' ' when atStart && index < leadingSpaces || atEnd && index >= trailingSpaces => "&#32;",
                _ when "\\`*_{}[]#!|~+-=".Contains(character) => "\\" + character,
                _ => character.ToString()
            });
        }
        return escaped.ToString();
    }

    internal static IEnumerable<(int Start, int Count, Mark? Mark)> InlineGroups(List<Node> nodes, int depth)
    {
        for (var start = 0; start < nodes.Count;)
        {
            var mark = nodes[start].Marks.ElementAtOrDefault(depth);
            var end = start + 1;
            while (end < nodes.Count && (mark is null
                ? nodes[end].Marks.Count <= depth
                : nodes[end].Marks.ElementAtOrDefault(depth) is { } next && mark.Eq(next))) end++;
            yield return (start, end - start, mark);
            start = end;
        }
    }

    internal static string MarkTag(Mark mark) => mark.Type.Name switch
    {
        "link" => "a",
        "bold" => "strong",
        "italic" => "em",
        "strike" => "del",
        "code" => "code",
        "underline" => "u",
        "superscript" => "sup",
        "subscript" => "sub",
        "highlight" => "mark",
        _ => throw Unsupported("mark", mark.Type.Name)
    };

    internal static string? Attribute(Node node, string name) => node.Attrs[name]?.GetValue<string>();
    internal static string? ResolveImageSource(Node image, Func<string, string?>? resolveImageUrl)
    {
        var resolved = Attribute(image, "id") is { Length: > 0 } id ? resolveImageUrl?.Invoke(id) : null;
        return !string.IsNullOrEmpty(resolved) ? resolved : Attribute(image, "src") is { Length: > 0 } source ? source : null;
    }

    internal static double[] ColumnWidths(Node cell) => cell.Attrs["colwidth"] is JsonArray values
        ? values.Select(value => value?.Deserialize<double>() ?? 0).ToArray() : [];

    internal static double Number(Node node, string name, double fallback) => node.Attrs.GetValueOrDefault(name)?.Deserialize<double>() ?? fallback;
    private static string? CellAlignment(Node cell) => Attribute(cell.Child(0), "textAlign") ?? Attribute(cell, "align");

    internal static string Alignment(Node node) => Attribute(node, "textAlign") ?? "left";
    internal static NotSupportedException Unsupported(string kind, string name) => new($"Cannot serialize unsupported {kind} '{name}' to Markdown.");

    private static int LongestRun(string text, char character)
    {
        var longest = 0;
        var current = 0;
        foreach (var value in text)
        {
            current = value == character ? current + 1 : 0;
            longest = Math.Max(longest, current);
        }
        return longest;
    }

    private static StringLineGroup Lines(string text, bool includeEmpty = false)
    {
        StringLineGroup lines = new(text.Count(value => value == '\n') + 1);
        if (text.Length == 0 && !includeEmpty) return lines;
        foreach (var line in text.Split('\n')) lines.Add(new StringSlice(line));
        return lines;
    }

    private class LinkRenderer : NormalizeObjectRenderer<LinkInline>
    {
        protected override void Write(NormalizeRenderer renderer, LinkInline link)
        {
            if (link.IsImage) renderer.Write('!');
            renderer.Write('[');
            renderer.WriteChildren(link);
            renderer.Write("](<").Write(EncodeDestination(link.Url ?? "")).Write('>');
            if (link.Title is not null)
                renderer.Write(" \"").Write(EncodeDestination(link.Title)).Write('"');
            renderer.Write(')');
        }

        private static string EncodeDestination(string value) => WebUtility.HtmlEncode(value.ReplaceLineEndings("\n"))
            .Replace("\\", "&#92;").Replace("|", "&#124;").Replace("\n", "&#10;").Replace("\t", "&#9;");
    }

    private class CodeSpanRenderer : NormalizeObjectRenderer<CodeInline>
    {
        protected override void Write(NormalizeRenderer renderer, CodeInline code)
        {
            var delimiter = new string('`', LongestRun(code.Content, '`') + 1);
            var pad = code.Content.StartsWith('`') || code.Content.EndsWith('`') ||
                code.Content.StartsWith(' ') && code.Content.EndsWith(' ') && code.Content.Any(value => value != ' ');
            renderer.Write(delimiter);
            if (pad) renderer.Write(' ');
            renderer.Write(code.Content);
            if (pad) renderer.Write(' ');
            renderer.Write(delimiter);
        }
    }

    private class HtmlRenderer : NormalizeObjectRenderer<HtmlBlock>
    {
        protected override void Write(NormalizeRenderer renderer, HtmlBlock block)
        {
            renderer.WriteLeafRawLines(block, false);
            renderer.FinishBlock(true);
        }
    }
}
