using System.Text.Json;
using System.Text.Json.Nodes;

using StepWise.Prose.Model;
using StepWise.Prose.Text.Json;

using Xunit;
using Xunit.Abstractions;

namespace StepWise.Documents;

public class MarkdownDocumentParserTests(ITestOutputHelper output)
{
    private static readonly Schema Schema = new(JsonSerializer.Deserialize<SchemaSpec>(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "lib", "schemas", "v0.json")),
        ProseJson.JsonOptions)!);

    private readonly MarkdownDocumentParser parser = new(Schema);

    [Theory]
    [InlineData("")]
    [InlineData(" \t\r\n\n")]
    [InlineData("[unused]: ./target.md\n")]
    public void Parse_EmptyOrDefinitionsOnly_ReturnsEmptyParagraph(string markdown) =>
        AssertDocument(markdown, Paragraph());

    [Fact]
    public void Parse_ParagraphsAndHeadings_PreservesLevelsAndBreaks()
    {
        AssertDocument("# Title\n\nSubtitle\n--------\n\nsoft\nline  \nhard\\\nbreak",
            new { type = "heading", attrs = new { textAlign = (string?)null, level = 1 }, content = new[] { Text("Title") } },
            new { type = "heading", attrs = new { textAlign = (string?)null, level = 2 }, content = new[] { Text("Subtitle") } },
            Paragraph(Text("soft line"), new { type = "hardBreak" }, Text("hard"), new { type = "hardBreak" }, Text("break")));
    }

    [Fact]
    public void Parse_NestedFormatting_ComposesMarksAndHonorsCodeExclusion()
    {
        AssertDocument("**bold *both* and `code`** ~~*gone*~~ &amp; \\*literal\\*",
            Paragraph(
                Text("bold ", "bold"),
                Text("both", "bold", "italic"),
                Text(" and ", "bold"),
                Text("code", "code"),
                Text(" "),
                Text("gone", "italic", "strike"),
                Text(" & *literal*")));
    }

    [Fact]
    public void Parse_LinksAndReferences_PreservesDestinationsAndSchemaDefaults()
    {
        AssertDocument("[**local**](../guide.md \"ignored\") [ref][guide] <https://example.com>\n\n[guide]: /docs \"ignored\"",
            Paragraph(
                LinkedText("local", "../guide.md", "bold", title: "ignored"), Text(" "),
                LinkedText("ref", "/docs", title: "ignored"), Text(" "),
                LinkedText("https://example.com", "https://example.com")));
    }

    [Fact]
    public void Parse_AutomaticAndEmailLinks_UsesLinkMarks()
    {
        AssertDocument("https://example.com <person@example.com>",
            Paragraph(LinkedText("https://example.com", "https://example.com"), Text(" "),
                LinkedText("person@example.com", "mailto:person@example.com")));
    }

    [Fact]
    public void Parse_CodeInsideLink_ExcludesTheLinkMark()
    {
        AssertDocument("[*label* `code`](./target)",
            Paragraph(LinkedText("label", "./target", "italic"), LinkedText(" ", "./target"), Text("code", "code")));
    }

    [Fact]
    public void Parse_Images_PreservesSourcePlainAltAndTitle()
    {
        AssertDocument("![a *small* &amp; image](./image.png \"Caption\") ![](empty.png)",
            Paragraph(
                new { type = "swImage", attrs = new { id = (string?)null, src = "./image.png", alt = "a small & image", title = "Caption", width = 100 } },
                Text(" "),
                new { type = "swImage", attrs = new { id = (string?)null, src = "empty.png", alt = "", title = (string?)null, width = 100 } }));
    }

    [Theory]
    [InlineData("![outer ![inner](in.png) label](out.png)", "outer inner label")]
    [InlineData("![outer ![**inner** ![deep &amp; `code`](deep.png)](in.png) label](out.png)", "outer inner deep & code label")]
    public void Parse_NestedImages_PreservesDescriptionsInPlainAltText(string markdown, string alt)
    {
        AssertDocument(markdown,
            Paragraph(new { type = "swImage", attrs = new { id = (string?)null, src = "out.png", alt, title = (string?)null, width = 100 } }));
    }

    [Fact]
    public void Parse_Lists_PreservesOrderedStartNestingAndLooseParagraphs()
    {
        AssertDocument("3. first\n   - nested\n4. second\n\n   another paragraph",
            new
            {
                type = "orderedList",
                attrs = new { start = 3, type = (string?)null },
                content = new object[]
                {
                    new
                    {
                        type = "listItem",
                        content = new object[]
                        {
                            Paragraph(Text("first")),
                            new
                            {
                                type = "bulletList",
                                content = new[] { new { type = "listItem", content = new[] { Paragraph(Text("nested")) } } }
                            }
                        }
                    },
                    new { type = "listItem", content = new[] { Paragraph(Text("second")), Paragraph(Text("another paragraph")) } }
                }
            });
    }

    [Fact]
    public void Parse_Blockquotes_PreservesParagraphsAndInlineFormatting()
    {
        AssertDocument("> first **bold**\n>\n> second",
            new { type = "blockquote", content = new[] { Paragraph(Text("first "), Text("bold", "bold")), Paragraph(Text("second")) } });
    }

    [Theory]
    [InlineData("```mermaid\ngraph LR\n  A --> B  \n\n```", "graph LR\n  A --> B  \n\n", "mermaid")]
    [InlineData("```csharp extra info\r\n  x\r\n```", "  x\r\n", "csharp")]
    [InlineData("    first\n      second  \n", "first\n  second  \n", null)]
    [InlineData("```\n```", "", null)]
    [InlineData("```\nlast", "last", null)]
    public void Parse_CodeBlocks_PreservesWhitespaceAndLanguage(string markdown, string text, string? language)
    {
        object expected = text.Length == 0
            ? new { type = "codeBlock", attrs = new { language } }
            : new { type = "codeBlock", attrs = new { language }, content = new[] { Text(text) } };
        AssertDocument(markdown, expected);
    }

    [Fact]
    public void Parse_PipeTables_PreservesHeadersBodyAndAlignment()
    {
        AssertDocument("| Left | Center | Right |\n| :--- | :---: | ---: |\n| **a** | b | c |\n\nafter",
            new
            {
                type = "table",
                content = new[]
                {
                    new { type = "tableRow", content = new[] { Cell("tableHeader", "left", Text("Left")), Cell("tableHeader", "center", Text("Center")), Cell("tableHeader", "right", Text("Right")) } },
                    new { type = "tableRow", content = new[] { Cell("tableCell", "left", Text("a", "bold")), Cell("tableCell", "center", Text("b")), Cell("tableCell", "right", Text("c")) } }
                }
            }, Paragraph(Text("after")));
    }

    [Fact]
    public void Parse_HorizontalRulesAndHtml_PreservesLiteralTextAndLineBoundaries()
    {
        AssertDocument("---\n\n<div>\nraw &amp; content\n</div>\n\ninline <b>HTML</b>",
            Paragraph(Text("---")),
            Paragraph(Text("<div>"), new { type = "hardBreak" }, Text("raw &amp; content"), new { type = "hardBreak" }, Text("</div>")),
            Paragraph(Text("inline <b>HTML</b>")));
    }

    [Theory]
    [InlineData("- # Heading", "listItem", "# Heading")]
    [InlineData("- ```text\n  code\n  ```", "listItem", "```text", "code", "```")]
    [InlineData("- > quote", "listItem", "> quote")]
    [InlineData("- | A |\n  | --- |\n  | cell |", "listItem", "| A |", "| --- |", "| cell |")]
    [InlineData("> # Heading", "blockquote", "# Heading")]
    [InlineData("> > nested", "blockquote", "> nested")]
    [InlineData("> - item", "blockquote", "- item")]
    [InlineData("> ```\n> code\n> ```", "blockquote", "```", "code")]
    [InlineData("> | A |\n> | --- |\n> | cell |", "blockquote", "| A |", "| --- |", "| cell |")]
    public void Parse_IncompatibleBlocks_PreservesTextInSurroundingContainer(
        string markdown, string containerType, params string[] preservedText)
    {
        var document = parser.Parse(markdown);
        document.Check();

        var container = containerType == "listItem" ? document.Child(0).Child(0) : document.Child(0);
        Assert.Equal(containerType, container.Type.Name);
        Assert.All(container.Content.Content, node => Assert.Equal("paragraph", node.Type.Name));
        foreach (var text in preservedText) Assert.Contains(text, container.TextContent);

        if (markdown.Contains('\n'))
            Assert.Contains(container.Child(0).Content.Content, node => node.Type.Name == "hardBreak");
    }

    [Fact]
    public void Parse_UnsupportedBlockInList_PreservesExactSourceAsParagraph()
    {
        AssertDocument("- # Heading\n\n  after",
            new
            {
                type = "bulletList",
                content = new[]
                {
                    new { type = "listItem", content = new[] { Paragraph(Text("# Heading")), Paragraph(Text("after")) } }
                }
            });
    }

    [Fact]
    public void Parse_PackagedReadme_ProducesValidDocumentThatRoundTrips()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "resources", "docs", "StepWise.Server", "src", "Orchestration", "README.md");
        var document = parser.Parse(File.ReadAllText(path));

        Assert.Equal("doc", document.Type.Name);
        Assert.False(string.IsNullOrWhiteSpace(document.TextContent));
        document.Check();

        var json = document.ToJSON().ToJsonElement();
        var restored = Node.FromJSON(Schema, NodeDto.FromJson(json));
        Assert.True(document.Eq(restored));
        restored.Check();
    }

    private void AssertDocument(string markdown, params object[] content)
    {
        var document = parser.Parse(markdown);
        document.Check();

        var expected = JsonSerializer.SerializeToNode(new { type = "doc", attrs = new { sourcePath = (string?)null, sourceHash = (string?)null }, content });
        var actual = JsonSerializer.SerializeToNode(document.ToJSON(), ProseJson.JsonOptions);
        output.WriteLine("Expected:\n{0}\nActual:\n{1}", expected!.ToJsonString(new() { WriteIndented = true }),
            actual!.ToJsonString(new() { WriteIndented = true }));
        Assert.True(JsonNode.DeepEquals(expected, actual));
    }

    private static object Paragraph(params object[] content) => content.Length == 0
        ? new { type = "paragraph", attrs = new { textAlign = (string?)null } }
        : new { type = "paragraph", attrs = new { textAlign = (string?)null }, content };

    private static object Text(string text, params string[] marks) => marks.Length == 0
        ? new { type = "text", text }
        : new { type = "text", text, marks = marks.Select(type => new { type }).ToArray() };

    private static object LinkedText(string text, string href, string? mark = null, string? title = null) => new
    {
        type = "text",
        text,
        marks = new object[] { new { type = "link", attrs = new { href, target = "_blank", rel = "noopener noreferrer nofollow", @class = (string?)null, title } } }
            .Concat(mark is null ? [] : new object[] { new { type = mark } }).ToArray()
    };

    private static object Cell(string type, string alignment, params object[] content) => new
    {
        type,
        attrs = new { colspan = 1, rowspan = 1, colwidth = (int[]?)null, align = alignment },
        content = new[] { new { type = "paragraph", attrs = new { textAlign = (string?)null }, content } }
    };
}
