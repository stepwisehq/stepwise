using System.Globalization;
using System.Text;

using AngleSharp;
using AngleSharp.Dom;
using AngleSharp.Html;
using AngleSharp.Html.Parser;

using Node = StepWise.Prose.Model.Node;
using static StepWise.Documents.MarkdownDocumentSerializer;

namespace StepWise.Documents;

internal class AngleSharpDocumentHtmlWriter(Func<string, string?>? resolveImageUrl)
{
    public string Write(Node node)
    {
        using var document = new HtmlParser().ParseDocument("");
        return Serialize(BuildNode(node, document));
    }

    public string WriteInlines(List<Node> nodes, int depth = 0)
    {
        using var document = new HtmlParser().ParseDocument("");
        return Serialize(BuildInlines(nodes, document, depth), new MarkdownInlineFormatter());
    }

    public string? ResolveImageSource(Node image) => MarkdownDocumentSerializer.ResolveImageSource(image, resolveImageUrl);

    public string WriteImage(Node image, string? source)
    {
        using var document = new HtmlParser().ParseDocument("");
        return Serialize(BuildImage(image, source, document), new MarkdownInlineFormatter());
    }

    private INode BuildNode(Node node, IDocument document) => node.Type.Name switch
    {
        "text" => document.CreateTextNode(node.Text!),
        "hardBreak" => document.CreateElement("br"),
        "paragraph" or "heading" => BuildTextBlock(node, document),
        "blockquote" => Element(document, "blockquote", BuildChildren(node, document)),
        "bulletList" => Element(document, "ul", BuildChildren(node, document)),
        "orderedList" => BuildOrderedList(node, document),
        "listItem" => Element(document, "li", BuildChildren(node, document)),
        "codeBlock" => BuildCodeBlock(node, document),
        "table" => Element(document, "table", BuildChildren(node, document)),
        "tableRow" => Element(document, "tr", BuildChildren(node, document)),
        "tableHeader" or "tableCell" => BuildCell(node, document),
        "swAlert" => Element(document, "blockquote",
            [Element(document, "p", Element(document, "strong", document.CreateTextNode(Attribute(node, "type") ?? "note"))),
                .. BuildChildren(node, document)]),
        "swEmbed" => BuildEmbed(node, document),
        "swImage" => BuildImage(node, ResolveImageSource(node), document),
        "metaData" or "keyValue" => document.CreateDocumentFragment(),
        _ => throw Unsupported("node", node.Type.Name)
    };

    private INode BuildInlines(List<Node> nodes, IDocument document, int depth = 0)
    {
        var fragment = document.CreateDocumentFragment();
        foreach (var (start, count, mark) in InlineGroups(nodes, depth))
        {
            var group = nodes.GetRange(start, count);
            if (mark is null)
            {
                foreach (var node in group) fragment.AppendChild(BuildNode(node, document));
                continue;
            }

            var element = Element(document, MarkTag(mark), BuildInlines(group, document, depth + 1));
            if (mark.Type.Name == "link")
            {
                element.SetAttribute("href", mark.Attrs["href"]?.GetValue<string>() ?? "");
                if (mark.Attrs["title"]?.GetValue<string>() is { } title) element.SetAttribute("title", title);
            }
            fragment.AppendChild(element);
        }
        return fragment;
    }

    private INode[] BuildChildren(Node parent, IDocument document) =>
        parent.Content.Content.Select(child => BuildNode(child, document)).ToArray();

    private IElement BuildTextBlock(Node node, IDocument document)
    {
        var tag = node.Type.Name == "heading" ? $"h{Number(node, "level", 1)}" : "p";
        var element = Element(document, tag, BuildInlines(node.Content.Content, document));
        if (Attribute(node, "textAlign") is "left" or "center" or "right" or "justify")
            element.SetAttribute("style", $"text-align: {Attribute(node, "textAlign")};");
        return element;
    }

    private IElement BuildOrderedList(Node node, IDocument document)
    {
        var element = Element(document, "ol", BuildChildren(node, document));
        element.SetAttribute("start", Number(node, "start", 1).ToString(CultureInfo.InvariantCulture));
        if (Attribute(node, "type") is { } type) element.SetAttribute("type", type);
        return element;
    }

    private static IElement BuildCodeBlock(Node node, IDocument document)
    {
        var code = Element(document, "code", document.CreateTextNode(node.TextContent));
        if (Attribute(node, "language") is { } language) code.SetAttribute("class", $"language-{language}");
        return Element(document, "pre", code);
    }

    private IElement BuildCell(Node node, IDocument document)
    {
        var element = Element(document, node.Type.Name == "tableHeader" ? "th" : "td", BuildChildren(node, document));
        foreach (var name in new[] { "colspan", "rowspan" })
        {
            var span = Number(node, name, 1);
            if (span != 1) element.SetAttribute(name, span.ToString(CultureInfo.InvariantCulture));
        }

        var widths = ColumnWidths(node);
        if (widths.Length > 0)
            element.SetAttribute("data-colwidth", string.Join(',', widths.Select(width => width.ToString(CultureInfo.InvariantCulture))));
        var width = widths.Sum();
        var style = width > 0 ? $"width: {width.ToString(CultureInfo.InvariantCulture)}px;" : "";
        if (Attribute(node, "align") is "left" or "center" or "right" or "justify")
            style += $" text-align: {Attribute(node, "align")};";
        if (style.Length > 0) element.SetAttribute("style", style.TrimStart());
        return element;
    }

    private static IElement BuildImage(Node image, string? source, IDocument document)
    {
        var alt = Attribute(image, "alt") ?? "";
        if (source is null)
        {
            var placeholder = Element(document, "span", document.CreateTextNode($"[Image: {alt} ({Attribute(image, "id") ?? "no source"})]"));
            placeholder.SetAttribute("data-image-id", Attribute(image, "id") ?? "");
            return placeholder;
        }

        var element = document.CreateElement("img");
        element.SetAttribute("src", source);
        element.SetAttribute("alt", alt);
        if (Attribute(image, "title") is { } title) element.SetAttribute("title", title);
        var width = Number(image, "width", 100);
        if (width != 100) element.SetAttribute("style", $"width: {width.ToString(CultureInfo.InvariantCulture)}%;");
        return element;
    }

    private static IElement BuildEmbed(Node node, IDocument document)
    {
        var source = Attribute(node, "src") ?? "";
        var iframe = document.CreateElement("iframe");
        iframe.SetAttribute("src", source);
        iframe.SetAttribute("title", "Embedded content");
        var link = Element(document, "a", document.CreateTextNode(source));
        link.SetAttribute("href", source);
        return Element(document, "div", iframe, Element(document, "p", link));
    }

    private static IElement Element(IDocument document, string tag, params INode[] children)
    {
        var element = document.CreateElement(tag);
        foreach (var child in children) element.AppendChild(child);
        return element;
    }

    private static string Serialize(INode node, IMarkupFormatter? formatter = null) =>
        node.ToHtml(formatter ?? HtmlMarkupFormatter.Instance).ReplaceLineEndings("\n").Replace("\n", "&#10;");

    private class MarkdownInlineFormatter : HtmlMarkupFormatter
    {
        public override string Text(ICharacterData text)
        {
            // Markdown still parses text between inline HTML tags; entities keep its syntax literal.
            StringBuilder escaped = new();
            foreach (var character in base.Text(text))
            {
                if ("\\`*_{}[]#!|~+-=():@.".Contains(character))
                    escaped.Append("&#").Append((int)character).Append(';');
                else escaped.Append(character);
            }
            return escaped.ToString();
        }
    }
}
