using System.Text.Json;
using System.Text.Json.Nodes;

using AngleSharp.Dom;
using AngleSharp.Html.Parser;

using Markdig;

using StepWise.Prose.Model;
using StepWise.Prose.Text.Json;

using Xunit;
using Xunit.Abstractions;

using Node = StepWise.Prose.Model.Node;

namespace StepWise.Documents;

public class AngleSharpDocumentHtmlWriterTests(ITestOutputHelper output)
{
    private static readonly string SchemaJson = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "lib", "schemas", "v0.json"));
    private static readonly Schema Schema = new(JsonSerializer.Deserialize<SchemaSpec>(SchemaJson, ProseJson.JsonOptions)!);

    [Theory]
    [InlineData(null)]
    [InlineData("A \"quoted\" & <title>")]
    public void Write_LinkTitle_PreservesOptionalEscapedMetadata(string? title)
    {
        var text = Schema.Text("Link", [Schema.Mark("link", new() { ["href"] = "../target", ["title"] = title })]);
        using var document = new HtmlParser().ParseDocument(new AngleSharpDocumentHtmlWriter(null).Write(N("paragraph", [text])));
        var link = Assert.Single(document.QuerySelectorAll("a"));
        Assert.Equal(title, link.GetAttribute("title"));
        Assert.Equal("../target", link.GetAttribute("href"));
    }

    [Theory]
    [InlineData("paragraph")]
    [InlineData("heading")]
    [InlineData("lists")]
    [InlineData("quote")]
    [InlineData("codeBlock")]
    [InlineData("table")]
    [InlineData("alert")]
    [InlineData("embed")]
    [InlineData("image")]
    [InlineData("unresolved")]
    [InlineData("metadata")]
    [InlineData("keyValue")]
    [InlineData("text")]
    [InlineData("break")]
    public void Write_SupportedContent_ProducesExpectedDom(string scenario)
    {
        var node = Fixture(scenario);
        node.Check();
        AngleSharpDocumentHtmlWriter writer = new(_ => "../resolved.png?a=\"b\"&c=<d>");
        AssertSameHtml(ExpectedHtml(scenario), writer.Write(node));
    }

    [Fact]
    public void WriteInlines_SharedAndOverlappingMarks_PreservesGroupingAndEscapesText()
    {
        List<Node> nodes = [T("a", "bold"), T("b<&>", "bold", "italic"), T("c", "italic"), N("hardBreak"), T(" `code` ", "code")];
        AngleSharpDocumentHtmlWriter writer = new(null);
        AssertSameHtml("<strong>a<em>b&lt;&amp;&gt;</em></strong><em>c</em><br><code> `code` </code>", writer.WriteInlines(nodes));
        AssertSameHtml("a<em>b&lt;&amp;&gt;</em>c<br> `code` ", writer.WriteInlines(nodes, depth: 1));
    }

    [Fact]
    public void Write_TextAndAttributes_UsesDomEscapingWithoutInterpretingMarkup()
    {
        const string source = "../image\" onerror=\"bad & <tag>\\name.png";
        var image = N("swImage", attrs: new() { ["src"] = source, ["alt"] = "<script> &amp; \"é\"", ["title"] = "'quoted' & <caption>" });
        AngleSharpDocumentHtmlWriter writer = new(null);
        var html = writer.Write(image);
        output.WriteLine(html);
        using var document = new HtmlParser().ParseDocument(html);
        var element = Assert.Single(document.Body!.Children);
        Assert.Equal("img", element.LocalName);
        Assert.Equal(source, element.GetAttribute("src"));
        Assert.False(element.HasAttribute("onerror"));
        Assert.Equal("<script> &amp; \"é\"", element.GetAttribute("alt"));
        Assert.Equal("'quoted' & <caption>", element.GetAttribute("title"));
        Assert.Empty(document.QuerySelectorAll("script"));
    }

    [Fact]
    public void Write_LineEndings_EncodesNewlinesToPreserveMarkdownHtmlBlocks()
    {
        var node = N("paragraph", [T("first\r\n\rsecond", "underline")], new() { ["textAlign"] = "center" });
        AngleSharpDocumentHtmlWriter writer = new(null);
        var html = writer.Write(node);
        Assert.Equal("<p style=\"text-align: center;\"><u>first&#10;&#10;second</u></p>", html);
        Assert.DoesNotContain('\r', html);
        Assert.DoesNotContain('\n', html);
        AssertSameHtml(html + "\n", Markdown.ToHtml(html + "\n"));
    }

    [Fact]
    public void WriteImages_UsesSharedResolutionAndRetainsSizingAndPlaceholder()
    {
        List<string> ids = [];
        AngleSharpDocumentHtmlWriter writer = new(id => { ids.Add(id); return "../resolved.png"; });
        var image = N("swImage", attrs: new() { ["id"] = "asset", ["src"] = "fallback.png", ["alt"] = "Photo", ["width"] = 37.5 });
        Assert.Equal("<img src=\"../resolved.png\" alt=\"Photo\" style=\"width: 37.5%;\">", writer.Write(image));
        Assert.Equal(["asset"], ids);
        Assert.Equal("fallback.png", new AngleSharpDocumentHtmlWriter(_ => null).ResolveImageSource(image));
        Assert.Equal("fallback.png", new AngleSharpDocumentHtmlWriter(null).ResolveImageSource(image));
        Assert.Equal("fallback.png", new AngleSharpDocumentHtmlWriter(_ => "").ResolveImageSource(image));
        Assert.Equal("<img src=\"override.png\" alt=\"Photo\" style=\"width: 37.5%;\">", writer.WriteImage(image, "override.png"));
        Assert.Equal(["asset"], ids);
        AssertSameHtml("<span data-image-id=\"asset\">[Image: Photo (asset)]</span>", writer.WriteImage(image, null));
        var unresolved = Fixture("unresolved");
        Assert.Equal("<span data-image-id=\"\">[Image: missing &lt;photo&gt; (no source)]</span>", new AngleSharpDocumentHtmlWriter(null).Write(unresolved));
    }

    [Fact]
    public void Write_RichTable_RetainsCellTypesSpansWidthsAndAllBlocks()
    {
        AngleSharpDocumentHtmlWriter writer = new(null);
        var html = writer.Write(Fixture("table"));
        using var document = new HtmlParser().ParseDocument(html);
        var cells = document.QuerySelectorAll("th,td");
        Assert.Equal(["th", "td", "td"], cells.Select(cell => cell.LocalName));
        Assert.Equal("2", cells[0].GetAttribute("rowspan"));
        Assert.Equal("2", cells[1].GetAttribute("colspan"));
        Assert.Equal("80,90", cells[1].GetAttribute("data-colwidth"));
        Assert.Equal("width: 170px;", cells[1].GetAttribute("style"));
        Assert.Equal(2, cells[1].Children.Length);
        Assert.Equal("p", cells[1].Children[0].LocalName);
        Assert.Equal("blockquote", cells[1].Children[1].LocalName);
        Assert.Contains("<strong>body</strong>", html);
    }

    [Fact]
    public void Write_RepeatedCalls_HasFreshDomAndDoesNotMutateInput()
    {
        var node = Fixture("table");
        var before = JsonSerializer.SerializeToNode(node.ToJSON(), ProseJson.JsonOptions);
        AngleSharpDocumentHtmlWriter writer = new(null);
        var html = writer.Write(node);
        Assert.Equal("<p>other</p>", writer.Write(P(T("other"))));
        Assert.Equal(html, writer.Write(node));
        Assert.Equal("<strong>inline</strong>", writer.WriteInlines([T("inline", "bold")]));
        Assert.Equal(html, writer.Write(node));
        Assert.True(JsonNode.DeepEquals(before, JsonSerializer.SerializeToNode(node.ToJSON(), ProseJson.JsonOptions)));
    }

    [Fact]
    public void Write_WorkflowAndUnknownContent_FailsExplicitly()
    {
        AngleSharpDocumentHtmlWriter writer = new(null);
        foreach (var node in new[] { N("workflowStep"), N("swStep", [P()]) })
            Assert.Contains(node.Type.Name, Assert.Throws<NotSupportedException>(() => writer.Write(node)).Message);

        var specification = JsonNode.Parse(SchemaJson)!;
        specification["nodes"]!["unknownNode"] = JsonSerializer.SerializeToNode(new { group = "top" });
        specification["marks"]!["unknownMark"] = new JsonObject();
        var otherSchema = new Schema(specification.Deserialize<SchemaSpec>(ProseJson.JsonOptions)!);
        Assert.Contains("unknownNode", Assert.Throws<NotSupportedException>(() => writer.Write(otherSchema.Node("unknownNode"))).Message);
        var text = otherSchema.Text("x", [otherSchema.Mark("unknownMark")]);
        Assert.Contains("unknownMark", Assert.Throws<NotSupportedException>(() => writer.WriteInlines([text])).Message);
    }

    private void AssertSameHtml(string expected, string actual)
    {
        output.WriteLine("Expected:\n{0}\nActual:\n{1}", expected, actual);
        DocumentHtmlAssertions.Equivalent(expected, actual);
    }

    private static string ExpectedHtml(string scenario) => scenario switch
    {
        "paragraph" => """
            <p><strong>one <em>both</em></strong> plain <a href="../a&quot;b&amp;c=&lt;d&gt;"><strong><em><del><u><sup><sub><mark>rich &lt;&amp;&gt; &quot;é&quot;</mark></sub></sup></u></del></em></strong></a></p>
            """,
        "heading" => """<h3 style="text-align: center;"><strong>Centered</strong></h3>""",
        "lists" => """<ol start="7"><li><p>first</p><ul><li><p><em>nested</em></p></li></ul></li><li><p>second</p><p>another</p></li></ol>""",
        "quote" => """<blockquote><p style="text-align: right;"><del>Right</del></p></blockquote>""",
        "codeBlock" => """<pre><code class="language-csharp&quot;&lt;&amp;">  first&lt;&amp;&gt;&#10;&#10;second  &#10;</code></pre>""",
        "table" => """
            <table><tr><th rowspan="2" data-colwidth="120" style="width: 120px;"><p>Header</p></th><td colspan="2" data-colwidth="80,90" style="width: 170px;"><p><strong>body</strong></p><blockquote><p><em>second</em></p></blockquote></td></tr><tr><td colspan="2"><p>spanned</p></td></tr></table>
            """,
        "alert" => """<blockquote><p><strong>warning&quot;&lt;&amp;</strong></p><p><strong>Read &lt;this&gt;</strong></p></blockquote>""",
        "embed" => """<div><iframe src="https://example.com/a&quot;b?x=&lt;&amp;\" title="Embedded content"></iframe><p><a href="https://example.com/a&quot;b?x=&lt;&amp;\">https://example.com/a&quot;b?x=&lt;&amp;\</a></p></div>""",
        "image" => """<img src="../resolved.png?a=&quot;b&quot;&amp;c=&lt;d&gt;" alt="&lt;&amp;&quot;&#39;é" title="Caption &amp; &lt; &gt;" style="width: 37.5%;">""",
        "unresolved" => """<span data-image-id="">[Image: missing &lt;photo&gt; (no source)]</span>""",
        "metadata" or "keyValue" => "",
        "text" => "literal &lt;div&gt; &amp;amp; &quot;&#39;é&#10;text",
        "break" => "<br>",
        _ => throw new ArgumentException(scenario)
    };

    private static Node Fixture(string scenario) => scenario switch
    {
        "paragraph" => P(T("one ", "bold"), T("both", "bold", "italic"), T(" plain "),
            Schema.Text("rich <&> \"é\"", [Schema.Mark("link", new() { ["href"] = "../a\"b&c=<d>" }),
                .. new[] { "bold", "italic", "strike", "underline", "superscript", "subscript", "highlight" }.Select(name => Schema.Mark(name))])),
        "heading" => N("heading", [T("Centered", "bold")], new() { ["level"] = 3, ["textAlign"] = "center" }),
        "lists" => N("orderedList", [N("listItem", [P(T("first")), N("bulletList", [N("listItem", [P(T("nested", "italic"))])])]),
            N("listItem", [P(T("second")), P(T("another"))])], new() { ["start"] = 7 }),
        "quote" => N("blockquote", [N("paragraph", [T("Right", "strike")], new() { ["textAlign"] = "right" })]),
        "codeBlock" => N("codeBlock", [T("  first<&>\r\n\r\nsecond  \n")], new() { ["language"] = "csharp\"<&" }),
        "table" => N("table", [N("tableRow", [N("tableHeader", [P(T("Header"))], new() { ["rowspan"] = 2, ["colwidth"] = new JsonArray(120) }),
            N("tableCell", [P(T("body", "bold")), N("blockquote", [P(T("second", "italic"))])], new() { ["colspan"] = 2, ["colwidth"] = new JsonArray(80, 90) })]),
            N("tableRow", [N("tableCell", [P(T("spanned"))], new() { ["colspan"] = 2 })])]),
        "alert" => N("swAlert", [P(T("Read <this>", "bold"))], new() { ["type"] = "warning\"<&" }),
        "embed" => N("swEmbed", attrs: new() { ["src"] = "https://example.com/a\"b?x=<&\\" }),
        "image" => N("swImage", attrs: new() { ["id"] = "asset", ["src"] = "fallback.png", ["alt"] = "<&\"'é", ["title"] = "Caption & < >", ["width"] = 37.5 }),
        "unresolved" => N("swImage", attrs: new() { ["alt"] = "missing <photo>" }),
        "metadata" => N("metaData", [N("keyValue", attrs: new() { ["key"] = "hidden", ["value"] = "text" })]),
        "keyValue" => N("keyValue"),
        "text" => T("literal <div> &amp; \"'é\r\ntext"),
        "break" => N("hardBreak"),
        _ => throw new ArgumentException(scenario)
    };

    private static Node N(string type, List<Node>? content = null, Attrs? attrs = null) => Schema.Node(type, attrs, content ?? []);
    private static Node P(params Node[] children) => N("paragraph", [.. children]);
    private static Node T(string text, params string[] marks) => Schema.Text(text, marks.Select(name => Schema.Mark(name)).ToList());
}

internal static class DocumentHtmlAssertions
{
    public static void Equivalent(string expected, string actual) =>
        Assert.True(JsonNode.DeepEquals(HtmlShape(expected), HtmlShape(actual)));

    private static JsonNode? HtmlShape(string html)
    {
        HtmlParser parser = new();
        using var document = parser.ParseDocument("");
        return JsonSerializer.SerializeToNode(parser.ParseFragment(html, document.Body!).Select(Shape));
    }

    private static object Shape(INode node) => new
    {
        type = node.NodeType.ToString(),
        name = node.NodeName,
        text = node is IText text ? text.Data : null,
        attributes = node is IElement element ? element.Attributes.ToDictionary(attribute => attribute.Name, attribute => attribute.Value) : null,
        content = node.ChildNodes.Select(Shape).ToArray()
    };

}
