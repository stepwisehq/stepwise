using System.Text.Json;
using System.Text.Json.Nodes;

using Markdig;

using StepWise.Prose.Model;
using StepWise.Prose.Text.Json;

using Xunit;
using Xunit.Abstractions;

namespace StepWise.Documents;

public class MarkdownDocumentSerializerTests(ITestOutputHelper output)
{
    private static readonly string SchemaJson = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "lib", "schemas", "v0.json"));
    private static readonly Schema Schema = new(JsonSerializer.Deserialize<SchemaSpec>(SchemaJson, ProseJson.JsonOptions)!);
    private readonly MarkdownDocumentParser parser = new(Schema);
    private readonly MarkdownDocumentSerializer serializer = new();

    [Fact]
    public void Serialize_NonDecimalOrderedList_UsesHtmlWithNumberingType()
    {
        const string type = "A";
        var list = N("orderedList", [N("listItem", [P(T("Item"))])], new() { ["start"] = 3, ["type"] = type });
        Assert.Equal($"<ol start=\"3\" type=\"{type}\"><li><p>Item</p></li></ol>\n", serializer.Serialize(Doc(list)));
    }

    [Theory]
    [InlineData(null, "center", true)]
    [InlineData("left", "center", true)]
    [InlineData("justify", "center", false)]
    public void Serialize_CellAlignment_ParagraphOverridesInheritedCellAlignment(string? paragraphAlign, string cellAlign, bool pipeTable)
    {
        Node CellWithAlignment(string type) => N(type,
            [N("paragraph", [T("Text")], new() { ["textAlign"] = paragraphAlign })], new() { ["align"] = cellAlign });
        var table = N("table", [N("tableRow", [CellWithAlignment("tableHeader")]), N("tableRow", [CellWithAlignment("tableCell")])]);
        var markdown = serializer.Serialize(Doc(table));
        if (!pipeTable)
        {
            Assert.StartsWith("<table>", markdown);
            Assert.Contains("text-align: justify;", markdown);
            return;
        }
        var restored = parser.Parse(markdown);
        Assert.Equal(paragraphAlign ?? cellAlign, restored.Child(0).Child(0).Child(0).Attrs["align"]?.GetValue<string>());
        Assert.DoesNotContain("<table>", markdown);
    }

    [Fact]
    public void Serialize_UnspecifiedTableAlignment_RemainsUnspecifiedOnReimport()
    {
        var table = N("table", [N("tableRow", [N("tableHeader", [P(T("Header"))])]), N("tableRow", [N("tableCell", [P(T("Body"))])])]);
        SerializeAndReparse(Doc(table));
    }

    [Fact]
    public void Serialize_InconsistentEffectiveCellAlignment_UsesHtmlAndPreservesInheritance()
    {
        var table = N("table", [
            N("tableRow", [N("tableHeader", [P(T("Header"))], new() { ["align"] = "center" })]),
            N("tableRow", [N("tableCell", [N("paragraph", [T("Body")], new() { ["textAlign"] = "left" })], new() { ["align"] = "center" })])]);
        var markdown = serializer.Serialize(Doc(table));
        Assert.Contains("<th style=\"text-align: center;\"><p>Header</p></th>", markdown);
        Assert.Contains("style=\"text-align: center;\"><p style=\"text-align: left;\">Body</p>", markdown);
    }

    [Fact]
    public void Serialize_ParagraphsHeadingsAndBreaks_ProducesCanonicalMarkdown()
    {
        var document = parser.Parse("# Title\n\nPlain **bold** and *italic*.\n\nfirst\\\nsecond");
        Assert.Equal("# Title\n\nPlain **bold** and *italic*.\n\nfirst\\\nsecond\n", SerializeAndReparse(document));
    }

    [Fact]
    public void Serialize_EmptyAndMetadataOnly_ReturnsEmptyString()
    {
        Assert.Equal("", serializer.Serialize(Doc(P())));
        Assert.Equal("", serializer.Serialize(Doc(N("metaData", [N("keyValue", attrs: new() { ["key"] = "x", ["value"] = "hidden" })]))));
        Assert.Equal("visible\n", serializer.Serialize(Doc(N("metaData"), P(T("visible")))));
    }

    [Theory]
    [InlineData("---")]
    [InlineData("# heading\n[link](target) <script> &amp; *bold* _italic_ ~~gone~~ ![image](x)")]
    [InlineData("https://example.com www.example.com person@example.com <https://example.com>")]
    [InlineData("1. first + second - third | cell | `code` \\ backslash")]
    [InlineData("1) first")]
    [InlineData("  leading and trailing  ")]
    [InlineData("a\tb")]
    public void Serialize_LiteralSyntaxAndAutomaticLinks_ReimportsAsPlainText(string text)
    {
        var document = Doc(P(T(text)));
        SerializeAndReparse(document);
    }

    [Fact]
    public void Serialize_ParserFallbackContent_RemainsLiteralOnReimport()
    {
        var document = parser.Parse("---\n\n<div>\nraw &amp; content\n</div>\n\n- # Heading\n\n  after");
        SerializeAndReparse(document);
    }

    [Theory]
    [InlineData("**bold *both* and** `code` ~~*gone*~~")]
    [InlineData("[**bold** and *italic*](../guide.md)")]
    [InlineData("**a *b***")]
    [InlineData("***a* b**")]
    [InlineData("word**middle**word")]
    [InlineData("~~gone~~")]
    public void Serialize_SharedAndNestedMarks_ReimportsCompleteDocument(string markdown) =>
        SerializeAndReparse(parser.Parse(markdown));

    [Fact]
    public void Serialize_LinkAcrossTextNodes_UsesOneCoherentLink()
    {
        var document = parser.Parse("[**bold** and *italic*](../guide.md)");
        Assert.Equal("[**bold** and *italic*](<../guide.md>)\n", SerializeAndReparse(document));
    }

    [Fact]
    public void Serialize_AmbiguousEmphasisBoundaries_UsesInlineHtml()
    {
        var document = Doc(P(T(" leading ", "bold"), T("x"), T("!", "italic"), T("word"), T("a", "bold"), T("b", "italic")));
        var markdown = serializer.Serialize(document);
        AssertHtmlEquivalent("<strong> leading </strong>x<em>!</em>word<strong>a</strong><em>b</em>\n", markdown);
        Assert.Contains("<strong> leading </strong>", Markdown.ToHtml(markdown));
    }

    [Fact]
    public void Serialize_OverlappingMarks_PreservesVisibleFormattingWithHtmlBoundaryFallback()
    {
        var document = Doc(P(T("a", "bold"), T("b", "bold", "italic"), T("c", "italic")));
        AssertHtmlEquivalent("<strong>a<em>b</em></strong><em>c</em>\n", serializer.Serialize(document));
    }

    [Theory]
    [InlineData("underline", "u")]
    [InlineData("highlight", "mark")]
    [InlineData("superscript", "sup")]
    [InlineData("subscript", "sub")]
    public void Serialize_RichInlineMarks_PreservesLiteralMarkdown(string mark, string tag)
    {
        const string text = "*literal* [label](target) `code` ~~strike~~ ![image](image.png) \\*escaped* &amp; <b>";
        var document = Doc(P(T(text, mark)));
        AssertRenderedHtml($"<p><{tag}>*literal* [label](target) `code` ~~strike~~ ![image](image.png) \\*escaped* &amp;amp; &lt;b&gt;</{tag}></p>\n", document);
    }

    [Fact]
    public void Serialize_AmbiguousBoldFallback_PreservesLiteralMarkdown()
    {
        var document = Doc(P(T(" *literal* [label](target) ", "bold"), T("after")));
        AssertRenderedHtml("<p><strong> *literal* [label](target) </strong>after</p>\n", document);
    }

    [Fact]
    public void Serialize_MultilineInlineCode_PreservesLiteralMarkdown()
    {
        var document = Doc(P(T("*literal*\r\n[label](target) `code`", "code")));
        AssertRenderedHtml("<p><code>*literal*&#10;[label](target) `code`</code></p>\n", document);
    }

    [Fact]
    public void Serialize_InlineHtmlInsideLink_PreservesLiteralTextAndDestination()
    {
        var text = Schema.Text("*literal* [label](other)", [Schema.Mark("link", new() { ["href"] = "../target" }), Schema.Mark("underline")]);
        AssertRenderedHtml("<p><a href=\"../target\"><u>*literal* [label](other)</u></a></p>\n", Doc(P(text)));
    }

    [Fact]
    public void Serialize_InlineHtmlInPipeTable_PreservesLiteralMarkdown()
    {
        var table = N("table", [N("tableRow", [Cell("tableHeader", "left", T("Header"))]),
            N("tableRow", [Cell("tableCell", "left", T("*literal* [label](target) |", "underline"))])]);
        var pipeline = new MarkdownPipelineBuilder().UsePipeTables(new() { UseHeaderForColumnCount = true }).Build();
        AssertRenderedHtml("<table>\n<thead>\n<tr>\n<th style=\"text-align: left;\">Header</th>\n</tr>\n</thead>\n<tbody>\n<tr>\n<td style=\"text-align: left;\"><u>*literal* [label](target) |</u></td>\n</tr>\n</tbody>\n</table>\n", Doc(table), pipeline);
    }

    [Fact]
    public void Serialize_UnresolvedImagePlaceholder_PreservesLiteralMarkdown()
    {
        var image = N("swImage", attrs: new() { ["id"] = "asset", ["alt"] = "*literal* [label](target)" });
        AssertRenderedHtml("<p><span data-image-id=\"asset\">[Image: *literal* [label](target) (asset)]</span></p>\n", Doc(P(image)));
    }

    [Fact]
    public void Serialize_InlineHtmlWithAutomaticLinks_PreservesLiteralUrlsAndEmails()
    {
        const string text = "https://example.com www.example.com person@example.com ~~strike~~";
        var pipeline = new MarkdownPipelineBuilder().UseAutoLinks()
            .UseEmphasisExtras(Markdig.Extensions.EmphasisExtras.EmphasisExtraOptions.Strikethrough).Build();
        AssertRenderedHtml($"<p><u>{text}</u></p>\n", Doc(P(T(text, "underline"))), pipeline);
    }

    [Fact]
    public void Serialize_CompleteHtmlBlock_PreservesLiteralMarkdownWithoutInlineEncoding()
    {
        var document = Doc(N("paragraph", [T("*literal* [label](target)", "underline")], new() { ["textAlign"] = "center" }));
        var markdown = serializer.Serialize(document);
        Assert.Equal("<p style=\"text-align: center;\"><u>*literal* [label](target)</u></p>\n", markdown);
        AssertRenderedHtml("<p style=\"text-align: center;\"><u>*literal* [label](target)</u></p>\n", document);
    }

    [Theory]
    [InlineData(false, 1, "<p><br></p>\n")]
    [InlineData(false, 2, "<p><br><br></p>\n")]
    [InlineData(true, 1, "<p>first<br></p>\n")]
    [InlineData(true, 2, "<p>first<br><br></p>\n")]
    public void Serialize_TrailingHardBreaks_PreservesBreaksWithoutVisibleBackslashes(bool withText, int breaks, string expectedHtml)
    {
        List<Node> children = withText ? [T("first")] : [];
        children.AddRange(Enumerable.Range(0, breaks).Select(_ => N("hardBreak")));
        AssertRenderedHtml(expectedHtml, Doc(P([.. children])));
    }

    [Fact]
    public void Serialize_TrailingHardBreakInsideNestedBlocks_PreservesBreakAndStructure()
    {
        var document = Doc(N("blockquote", [P(T("quoted"), N("hardBreak"))]),
            N("bulletList", [N("listItem", [P(T("listed"), N("hardBreak"))])]),
            N("heading", [T("heading"), N("hardBreak")], new() { ["level"] = 2 }));
        AssertRenderedHtml("<blockquote>\n<p>quoted<br></p>\n</blockquote>\n<ul>\n<li>listed<br></li>\n</ul>\n<h2>heading<br></h2>\n", document);
    }

    [Theory]
    [InlineData("plain", "`plain`\n")]
    [InlineData("a`b``c", "```a`b``c```\n")]
    [InlineData("`edge`", "`` `edge` ``\n")]
    [InlineData(" surrounded ", "`  surrounded  `\n")]
    [InlineData(" ", "` `\n")]
    [InlineData("   ", "`   `\n")]
    [InlineData(" leading", "` leading`\n")]
    [InlineData("trailing ", "`trailing `\n")]
    public void Serialize_InlineCode_PreservesDelimitersAndSpaces(string text, string expected)
    {
        var document = Doc(P(T(text, "code")));
        Assert.Equal(expected, SerializeAndReparse(document));
    }

    [Theory]
    [InlineData("", "```csharp\n```\n", "")]
    [InlineData("x", "```csharp\nx\n```\n", "x\n")]
    [InlineData("\n", "```csharp\n\n```\n", "\n")]
    [InlineData("  x  \r\n\r\n", "```csharp\n  x  \n\n```\n", "  x  \n\n")]
    [InlineData("```\n  nested\n````\n", "`````csharp\n```\n  nested\n````\n`````\n", "```\n  nested\n````\n")]
    public void Serialize_CodeBlocks_NormalizesLineEndingsAndAddsRequiredFinalContentNewline(string text, string expected, string normalized)
    {
        var document = Doc(N("codeBlock", text.Length == 0 ? [] : [T(text)], new() { ["language"] = "csharp" }));
        var restored = Doc(N("codeBlock", normalized.Length == 0 ? [] : [T(normalized)], new() { ["language"] = "csharp" }));
        Assert.Equal(expected, SerializeAndReparse(document, restored));
    }

    [Fact]
    public void Serialize_ListsAndQuotes_RetainsNestingLooseParagraphsAndOrderedStart()
    {
        var document = parser.Parse("3. first\n   - nested\n4. second\n\n   another paragraph\n\n> first **bold**\n>\n> second");
        var markdown = SerializeAndReparse(document);
        Assert.StartsWith("3. first", markdown);
        Assert.Contains("- nested", markdown);
        Assert.Contains("4. second", markdown);
        Assert.Contains("> first **bold**", markdown);
        output.WriteLine(markdown);
    }

    [Fact]
    public void Serialize_DestinationsAndTitles_PreservesPunctuationAndRelativeUrls()
    {
        const string destination = "../a b(c)\\d\"<&|.png";
        const string title = "a \"quoted\" \\ title & < >";
        var linked = Schema.Text("label", [Schema.Mark("link", new() { ["href"] = destination, ["title"] = title })]);
        var image = N("swImage", attrs: new() { ["src"] = destination, ["alt"] = "a *plain* [alt] & <tag>", ["title"] = title });
        SerializeAndReparse(Doc(P(linked, T(" "), image)));
    }

    [Fact]
    public void Serialize_UploadedImages_UsesResolverBeforeExplicitSource()
    {
        List<string> ids = [];
        var image = N("swImage", attrs: new() { ["id"] = "asset", ["src"] = "./fallback.png", ["alt"] = "Photo" });
        var markdown = serializer.Serialize(Doc(P(image)), id => { ids.Add(id); return "../resolved.png"; });
        Assert.Equal("![Photo](<../resolved.png>)\n", markdown);
        Assert.Equal(["asset"], ids);
        Assert.Equal("![Photo](<./fallback.png>)\n", serializer.Serialize(Doc(P(image)), _ => null));
        Assert.Equal("![Photo](<./fallback.png>)\n", serializer.Serialize(Doc(P(image))));
    }

    [Fact]
    public void Serialize_UnresolvedImages_PreservesIdAndAltInReadablePlaceholder()
    {
        var image = N("swImage", attrs: new() { ["id"] = "a\"<&", ["alt"] = "missing <photo>" });
        AssertHtmlEquivalent("<span data-image-id=\"a&quot;&lt;&amp;\">[Image: missing &lt;photo&gt; (a&quot;&lt;&amp;)]</span>\n", serializer.Serialize(Doc(P(image))));
    }

    [Fact]
    public void Serialize_SimpleTables_PreservesHeadersAlignmentAndEscapesPipesOnce()
    {
        var table = N("table", [
            N("tableRow", [Cell("tableHeader", "left", T("A|B")), Cell("tableHeader", "center", T("Center")), Cell("tableHeader", "right", T("Right"))]),
            N("tableRow", [Cell("tableCell", "left", T("a\\|b")), Cell("tableCell", "center", T("code", "code")), Cell("tableCell", "right", T("bold", "bold"))])
        ]);
        Assert.Equal("| A\\|B | Center | Right |\n| :--- | :---: | ---: |\n| a\\\\\\|b | `code` | **bold** |\n", SerializeAndReparse(Doc(table)));
    }

    [Theory]
    [InlineData("x|y")]
    [InlineData("x\\|y")]
    public void Serialize_TableCodePipes_ProducesGfmEscapingAndExposesLegacyParserDifference(string text)
    {
        var table = N("table", [N("tableRow", [Cell("tableHeader", "left", T("A"))]), N("tableRow", [Cell("tableCell", "left", T(text, "code"))])]);
        var expected = Doc(N("table", [table.Child(0), N("tableRow", [Cell("tableCell", "left", T(text.Replace("|", "\\|"), "code"))])]));
        var markdown = SerializeAndReparse(Doc(table), expected);
        Assert.Equal($"| A |\n| :--- |\n| `{text.Replace("|", "\\|")}` |\n", markdown);
        var rendered = Markdown.ToHtml(markdown, new MarkdownPipelineBuilder()
            .UsePipeTables(new Markdig.Extensions.Tables.PipeTableOptions { UseGfmRules = true }).Build());
        Assert.Contains($"<code>{text}</code>", rendered);
    }

    [Fact]
    public void Serialize_SimpleTableWithRichMarks_KeepsPipeStructure()
    {
        var table = N("table", [N("tableRow", [Cell("tableHeader", "left", T("A"))]), N("tableRow", [Cell("tableCell", "left", T("a|b", "underline"))])]);
        Assert.Equal("| A |\n| :--- |\n| <u>a&#124;b</u> |\n", serializer.Serialize(Doc(table)));
        var image = Schema.Node("swImage", new() { ["src"] = "a|b.png" }, marks: new List<Mark> { Schema.Mark("code") });
        var markedImageTable = N("table", [table.Child(0), N("tableRow", [Cell("tableCell", "left", image)])]);
        Assert.Equal("| A |\n| :--- |\n| <code><img src=\"a&#124;b.png\" alt=\"\"></code> |\n", serializer.Serialize(Doc(markedImageTable)));
    }

    [Fact]
    public void Serialize_RichTables_PreservesCellTypesSpansWidthsAndChildBlocks()
    {
        var table = N("table", [
            N("tableRow", [N("tableHeader", [P(T("Head", "bold"))], new() { ["rowspan"] = 2, ["colwidth"] = new JsonArray(120) }),
                N("tableCell", [P(T("First")), P(T("Second <&>"))], new() { ["colspan"] = 2, ["colwidth"] = new JsonArray(80, 90) })]),
            N("tableRow", [N("tableCell", [N("paragraph", [T("Right", "italic")], new() { ["textAlign"] = "right" })], new() { ["colspan"] = 2 })])
        ]);
        var markdown = serializer.Serialize(Doc(table, P(T("after"))));
        AssertHtmlEquivalent("<table><tr><th rowspan=\"2\" data-colwidth=\"120\" style=\"width: 120px;\"><p><strong>Head</strong></p></th><td colspan=\"2\" data-colwidth=\"80,90\" style=\"width: 170px;\"><p>First</p><p>Second &lt;&amp;&gt;</p></td></tr><tr><td colspan=\"2\"><p style=\"text-align: right;\"><em>Right</em></p></td></tr></table>\n\nafter\n", markdown);
        Assert.Contains("<p>after</p>", Markdown.ToHtml(markdown));
        output.WriteLine(markdown);
    }

    [Theory]
    [InlineData("headerless")]
    [InlineData("mixed")]
    [InlineData("ragged")]
    [InlineData("alignment")]
    [InlineData("break")]
    [InlineData("multiple")]
    [InlineData("width")]
    [InlineData("span")]
    public void Serialize_NonPipeTableShapes_UsesHtml(string shape)
    {
        var header = N("tableRow", [Cell(shape is "headerless" or "mixed" ? "tableCell" : "tableHeader", "left", T("A")), Cell(shape == "headerless" ? "tableCell" : "tableHeader", "left", T("B"))]);
        var first = Cell("tableCell", shape == "alignment" ? "right" : "left", T("a"));
        if (shape == "break") first = Cell("tableCell", "left", T("a"), N("hardBreak"), T("b"));
        if (shape == "multiple") first = N("tableCell", [P(T("a")), P(T("b"))]);
        if (shape == "width") first = N("tableCell", [P(T("a"))], new() { ["colwidth"] = new JsonArray(100) });
        if (shape == "span") first = N("tableCell", [P(T("a"))], new() { ["colspan"] = 2 });
        var body = N("tableRow", shape == "ragged" ? [first] : [first, Cell("tableCell", "left", T("b"))]);
        var markdown = serializer.Serialize(Doc(N("table", [header, body])));
        Assert.StartsWith("<table>", markdown);
        Assert.DoesNotContain("| :---", markdown);
    }

    [Fact]
    public void Serialize_RichMarksAlignmentAndResizedImages_EncodesHtmlAndRendersDescendantsAsHtml()
    {
        var image = N("swImage", attrs: new() { ["id"] = "asset", ["src"] = "fallback", ["alt"] = "<&\"", ["title"] = "A & B", ["width"] = 37.5 });
        var document = Doc(N("heading", [T("Centered", "bold")], new() { ["level"] = 2, ["textAlign"] = "center" }),
            P(T("rich <&>", "underline", "superscript", "subscript", "highlight")), P(image));
        var markdown = serializer.Serialize(document, _ => "../a\"b&c.png");
        AssertHtmlEquivalent("<h2 style=\"text-align: center;\"><strong>Centered</strong></h2>\n\n<u><sup><sub><mark>rich &lt;&amp;&gt;</mark></sub></sup></u>\n\n<img src=\"../a&quot;b&amp;c.png\" alt=\"&lt;&amp;&quot;\" title=\"A &amp; B\" style=\"width: 37.5%;\">\n", markdown);
        output.WriteLine(markdown);
    }

    [Fact]
    public void Serialize_AlertsAndEmbeds_UsesVisibleLabelAndSourceLink()
    {
        var alert = N("swAlert", [P(T("Read <this>", "bold"))], new() { ["type"] = "warning<&" });
        var embed = N("swEmbed", attrs: new() { ["src"] = "https://example.com/?a=\"b\"&c=d" });
        AssertHtmlEquivalent("<blockquote><p><strong>warning&lt;&amp;</strong></p><p><strong>Read &lt;this&gt;</strong></p></blockquote>\n\n<div><iframe src=\"https://example.com/?a=&quot;b&quot;&amp;c=d\" title=\"Embedded content\"></iframe><p><a href=\"https://example.com/?a=&quot;b&quot;&amp;c=d\">https://example.com/?a=&quot;b&quot;&amp;c=d</a></p></div>\n", serializer.Serialize(Doc(alert, embed)));
    }

    [Fact]
    public void Serialize_WorkflowAndUnknownContent_FailsExplicitly()
    {
        Assert.Contains("swStep", Assert.Throws<NotSupportedException>(() => serializer.Serialize(Doc(N("swStep", [P()])))).Message);
        var table = N("table", [N("tableRow", [N("tableCell", [N("workflowStep")])])]);
        Assert.Contains("workflowStep", Assert.Throws<NotSupportedException>(() => serializer.Serialize(Doc(table))).Message);

        var specification = JsonNode.Parse(SchemaJson)!;
        specification["nodes"]!["unknownNode"] = JsonSerializer.SerializeToNode(new { group = "top" });
        specification["marks"]!["unknownMark"] = new JsonObject();
        var otherSchema = new Schema(specification.Deserialize<SchemaSpec>(ProseJson.JsonOptions)!);
        Assert.Contains("unknownNode", Assert.Throws<NotSupportedException>(() => serializer.Serialize(otherSchema.Node("doc", content: new List<Node> { otherSchema.Node("unknownNode") }))).Message);
        var unknownMark = otherSchema.Text("x", [otherSchema.Mark("unknownMark")]);
        Assert.Contains("unknownMark", Assert.Throws<NotSupportedException>(() => serializer.Serialize(otherSchema.Node("doc", content: new List<Node> { otherSchema.Node("paragraph", content: new List<Node> { unknownMark }) }))).Message);
    }

    [Fact]
    public void Serialize_RepeatedCalls_IsDeterministicAndDoesNotMutateDocument()
    {
        var document = parser.Parse("# Title\n\n- **first**\n  - second\n\n| A |\n| --- |\n| `x|y` |");
        var before = JsonSerializer.SerializeToNode(document.ToJSON(), ProseJson.JsonOptions);
        var markdown = serializer.Serialize(document);
        Assert.Equal(markdown, serializer.Serialize(document));
        Assert.Equal("plain\n", serializer.Serialize(Doc(P(T("plain")))));
        Assert.Equal(markdown, serializer.Serialize(document));
        Assert.True(JsonNode.DeepEquals(before, JsonSerializer.SerializeToNode(document.ToJSON(), ProseJson.JsonOptions)));
    }

    [Fact]
    public void Serialize_PackagedReadme_ReimportsValidDocumentWithUsefulContent()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "resources", "docs", "StepWise.Server", "src", "Orchestration", "README.md");
        var document = parser.Parse(File.ReadAllText(path));
        var markdown = serializer.Serialize(document);
        var restored = parser.Parse(markdown);
        restored.Check();
        Assert.Contains("Orchestration", restored.TextContent);
        Assert.Contains("OrchestrationService", restored.TextContent);
        Assert.Contains(restored.Content.Content, node => node.Type.Name == "heading");
        Assert.Contains(restored.Content.Content, node => node.Type.Name == "codeBlock");
        Assert.False(string.IsNullOrWhiteSpace(markdown));
    }


    [Fact]
    public void Serialize_CodeExclusionsAndWhitespaceBoundaries_UsesHtmlWithoutLosingFormatting()
    {
        var document = parser.Parse("**bold *both* and `code`**");
        AssertHtmlEquivalent("<strong>bold <em>both</em> and </strong>`code`\n", serializer.Serialize(document));
    }

    [Fact]
    public void Serialize_CodeMarkedBreakAndImage_RetainsInlineNodesInHtml()
    {
        var hardBreak = Schema.Node("hardBreak", marks: new List<Mark> { Schema.Mark("code") });
        var image = Schema.Node("swImage", new() { ["src"] = "relative.png" }, marks: new List<Mark> { Schema.Mark("code") });
        var document = Doc(P(T("before", "code"), hardBreak, image));
        document.Check();
        AssertHtmlEquivalent("<code>before<br><img src=\"relative.png\" alt=\"\"></code>\n", serializer.Serialize(document));
    }

    [Fact]
    public void Serialize_SimpleTablesWithEscapedDestinations_PreservesInlineContent()
    {
        var linked = Schema.Text("label|text", [Schema.Mark("link", new() { ["href"] = "../a|b(c)\\d" })]);
        var image = N("swImage", attrs: new() { ["src"] = "../a|b.png", ["alt"] = "a|b", ["title"] = "a|b\\c" });
        var table = N("table", [N("tableRow", [Cell("tableHeader", "left", T("A"))]), N("tableRow", [Cell("tableCell", "left", linked, T(" "), image)])]);
        SerializeAndReparse(Doc(table));
    }

    [Fact]
    public void Serialize_HtmlBlocksInsideListsAndQuotes_RendersAllDescendantsAsHtml()
    {
        var aligned = N("paragraph", [T("text", "bold")], new() { ["textAlign"] = "right" });
        var table = N("table", [N("tableRow", [N("tableCell", [N("bulletList", [N("listItem", [aligned])]), N("blockquote", [aligned])])])]);
        AssertHtmlEquivalent("<table><tr><td><ul><li><p style=\"text-align: right;\"><strong>text</strong></p></li></ul><blockquote><p style=\"text-align: right;\"><strong>text</strong></p></blockquote></td></tr></table>\n", serializer.Serialize(Doc(table)));
    }

    [Fact]
    public void Serialize_AdjacentLists_UsesDifferentMarkersToRetainSeparateLists()
    {
        var document = Doc(N("bulletList", [N("listItem", [P(T("a"))])]),
            N("bulletList", [N("listItem", [P(T("b"))])]),
            N("orderedList", [N("listItem", [P(T("c"))])], new() { ["start"] = 3 }),
            N("orderedList", [N("listItem", [P(T("d"))])], new() { ["start"] = 7 }));
        Assert.Equal("- a\n\n+ b\n\n3. c\n\n7) d\n", SerializeAndReparse(document));
    }

    [Fact]
    public void Serialize_InlineHtmlWithNewlines_EncodesLineEndingsToRetainOneBlock()
    {
        var document = Doc(N("paragraph", [T("first\r\n\r\nsecond", "underline")], new() { ["textAlign"] = "center" }), P(T("after")));
        var markdown = serializer.Serialize(document);
        AssertHtmlEquivalent("<p style=\"text-align: center;\"><u>first&#10;&#10;second</u></p>\n\nafter\n", markdown);
        Assert.Contains("<u>first&#10;&#10;second</u></p>", Markdown.ToHtml(markdown));
        AssertHtmlEquivalent("<code>first&#10;second</code>\n", serializer.Serialize(Doc(P(T("first\r\nsecond", "code")))));
    }

    private void AssertHtmlEquivalent(string expected, string actual)
    {
        output.WriteLine("Expected:\n{0}\nActual:\n{1}", expected, actual);
        Assert.EndsWith("\n", actual);
        Assert.False(actual.EndsWith("\n\n"));
        DocumentHtmlAssertions.Equivalent(expected, actual);
        DocumentHtmlAssertions.Equivalent(Markdown.ToHtml(expected), Markdown.ToHtml(actual));
    }

    private void AssertRenderedHtml(string expectedHtml, Node document, MarkdownPipeline? pipeline = null)
    {
        document.Check();
        var markdown = serializer.Serialize(document);
        var rendered = Markdown.ToHtml(markdown, pipeline);
        output.WriteLine("Markdown:\n{0}\nRendered:\n{1}", markdown, rendered);
        DocumentHtmlAssertions.Equivalent(expectedHtml, rendered);
    }

    private string SerializeAndReparse(Node document, Node? expected = null)
    {
        document.Check();
        var markdown = serializer.Serialize(document);
        var restored = parser.Parse(markdown);
        restored.Check();
        output.WriteLine(markdown);
        output.WriteLine("Expected:\n{0}\nActual:\n{1}",
            JsonSerializer.Serialize((expected ?? document).ToJSON(), ProseJson.JsonOptions),
            JsonSerializer.Serialize(restored.ToJSON(), ProseJson.JsonOptions));
        Assert.True((expected ?? document).Eq(restored));
        return markdown;
    }

    private static Node N(string type, List<Node>? content = null, Attrs? attrs = null) => Schema.Node(type, attrs, content ?? []);
    private static Node Doc(params Node[] children) => N("doc", [.. children]);
    private static Node P(params Node[] children) => N("paragraph", [.. children]);
    private static Node T(string text, params string[] marks) => Schema.Text(text, marks.Select(name => Schema.Mark(name)).ToList());
    private static Node Cell(string type, string alignment, params Node[] children) => N(type, [P(children)], new() { ["align"] = alignment });
}
