using System.Text.Json;
using StepWise.Prose.Model;
using StepWise.Prose.Text.Json;
using Xunit;

namespace StepWise.Pages;

public class MarkdownImportTests
{
    private static readonly Schema Schema = new(JsonSerializer.Deserialize<SchemaSpec>(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "lib", "schemas", "v0.json")),
        ProseJson.JsonOptions)!);

    [Fact]
    public void Plan_GapsAndSections_UsesImportedAncestorsAndOrdersSiblings()
    {
        var pages = MarkdownImport.Plan(Schema, new()
        {
            ["z/README.md"] = "# Section",
            ["z/gap/child.md"] = "## Not the title\n\n# Child title",
            ["z/a.md"] = "Article",
            ["orphan/gap/article-name.md"] = "Article",
            ["README.md"] = "# Introduction",
            ["z/nested/README.md"] = "Nested"
        }, PagePath);

        Assert.Equal(new[] { "README.md", "orphan/gap/article-name.md", "z/README.md", "z/a.md", "z/gap/child.md", "z/nested/README.md" },
            pages.Select(page => page.Path));
        var section = pages.Single(page => page.Path == "z/README.md");
        Assert.All(pages.Take(3), page => Assert.Null(page.ParentId));
        Assert.All(pages.Skip(3), page => Assert.Equal(section.Id, page.ParentId));
        Assert.Equal(new[] { "Introduction", "article name", "Section", "a", "Child title", "nested" }, pages.Select(page => page.Name));
        Assert.Contains("Child title", pages.Single(page => page.Name == "Child title").Content.TextContent);
    }

    [Fact]
    public void Plan_TooManyImportedAncestors_ReportsSourcePath()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => MarkdownImport.Plan(Schema, new()
        {
            ["a/README.md"] = "a",
            ["a/b/README.md"] = "b",
            ["a/b/c/README.md"] = "c",
            ["a/b/c/d.md"] = "d"
        }, PagePath));
        Assert.Contains("a/b/c/d.md", exception.Message);
    }

    [Theory]
    [InlineData("# Café\r\n\r\n[Guide](./guide.md)\r\n", "b97c7492554177c4a60ee699e21d579272b0e4efd554ecde005bcb8e0424f262")]
    [InlineData("# Café\n\n[Guide](./guide.md)\n", "1f9ad6867ac27cbb39aa6bb53e932fc88260008e92307fae1a4f2263d58b327b")]
    public void Plan_MarkdownSource_PreservesPathAndHashesOriginalUtf8BeforeLinkRewriting(string markdown, string expectedHash)
    {
        var pages = MarkdownImport.Plan(Schema, new()
        {
            ["section/README.md"] = markdown,
            ["section/guide.md"] = "# Guide"
        }, PagePath);
        var page = pages.Single(page => page.Path == "section/README.md");
        var guide = pages.Single(page => page.Path == "section/guide.md");

        Assert.Equal("section/README.md", page.Content.Attrs["sourcePath"]!.GetValue<string>());
        Assert.Equal(expectedHash, page.Content.Attrs["sourceHash"]!.GetValue<string>());
        Assert.Equal(new[] { PagePath(guide.Id) }, Links(page.Content));
        page.Content.Check();
    }

    [Fact]
    public void Plan_ForwardAndReciprocalLinks_ResolvesOnlySelectedMarkdownLinks()
    {
        var pages = MarkdownImport.Plan(Schema, new()
        {
            ["README.md"] = "# Home\n\n[Forward](./section/next.md#part) [missing](unselected.md) [external](https://example.com/file.md) [anchor](#part)\n\n`[literal](section/next.md)`\n\n```md\n[example](section/next.md)\n```",
            ["section/next.md"] = "# Next\n\n[Back][home]\n\n[home]: ../README.md"
        }, PagePath);
        var home = pages.Single(page => page.Path == "README.md");
        var next = pages.Single(page => page.Path == "section/next.md");

        Assert.Equal(new[] { $"{PagePath(next.Id)}#part", "unselected.md", "https://example.com/file.md", "#part" }, Links(home.Content));
        Assert.Equal(new[] { PagePath(home.Id) }, Links(next.Content));
        Assert.Contains("[literal](section/next.md)", home.Content.TextContent);
        Assert.Contains("[example](section/next.md)", home.Content.TextContent);
        Assert.All(pages, page => page.Content.Check());
    }

    [Theory]
    [InlineData("section/page.md", "../README.md#top", "README.md")]
    [InlineData("section/page.md", "./a%20b.md", "section/a b.md")]
    [InlineData("README.md", "../outside.md", null)]
    [InlineData("README.md", "https://example.com/a.md", null)]
    [InlineData("README.md", "#heading", null)]
    public void ResolvePath_RelativeDestination_UsesCollectionBoundary(string source, string url, string? expected) =>
        Assert.Equal(expected, MarkdownImport.ResolvePath(source, url));

    [Fact]
    public void Plan_ImportedImages_UsesNativeFileIdsAndPreservesOtherDestinations()
    {
        var fileId = Guid.CreateVersion7();
        var page = Assert.Single(MarkdownImport.Plan(Schema, new()
        {
            ["knowledge/pages.md"] = """
                ![Move ![pages](media/icon.gif)](./media/move%20pages.gif "Caption")
                ![Again](media/move%20pages.gif)
                ![External](https://example.com/guide.gif)
                ![Missing](media/missing.gif)
                ![Outside](../../media/move%20pages.gif)
                """
        }, PagePath, path => path switch
        {
            "knowledge/media/move pages.gif" => fileId,
            "knowledge/media/icon.gif" => Guid.CreateVersion7(),
            _ => null
        }));

        Assert.Equal("knowledge/media/move pages.gif", Assert.Single(page.ImagePaths));
        var images = page.Content.Child(0).Content.Content.Where(node => node.Type.Name == "swImage").ToList();
        Assert.Equal(new string?[] { fileId.ToString(), fileId.ToString(), null, null, null },
            images.Select(image => image.Attrs["id"]?.GetValue<string>()));
        Assert.Equal(new string?[] { null, null, "https://example.com/guide.gif", "media/missing.gif", "../../media/move%20pages.gif" },
            images.Select(image => image.Attrs["src"]?.GetValue<string>()));
        Assert.Equal("Move pages", images[0].Attrs["alt"]!.GetValue<string>());
        Assert.Equal("Caption", images[0].Attrs["title"]!.GetValue<string>());
        page.Content.Check();
    }

    [Fact]
    public void Plan_PackagedHandbook_HasValidDocumentsAndNoUnresolvedLocalMarkdownLinks()
    {
        var directory = Path.Combine(AppContext.BaseDirectory, "resources", "handbook");
        Assert.True(Directory.Exists(directory), "Packaged handbook is missing.");
        var files = Directory.GetFiles(directory, "*.md", SearchOption.AllDirectories).ToDictionary(
            path => Path.GetRelativePath(directory, path).Replace('\\', '/'), File.ReadAllText);
        Assert.NotEmpty(files);
        var pages = MarkdownImport.Plan(Schema, files, PagePath);

        foreach (var page in pages)
        {
            page.Content.Check();
            foreach (var link in Links(page.Content))
            {
                if (link.StartsWith('#') || Uri.TryCreate(link, UriKind.Absolute, out var uri) && !uri.IsFile) continue;
                Assert.Contains(link.Split('#', '?')[0], pages.Select(target => PagePath(target.Id)));
            }
        }
    }

    private static string PagePath(Guid id) => $"/example/{id}";

    private static IEnumerable<string> Links(Node node)
    {
        foreach (var mark in node.Marks.Where(mark => mark.Type.Name == "link"))
            yield return mark.Attrs["href"]!.GetValue<string>();
        foreach (var child in node.Content.Content)
            foreach (var link in Links(child))
                yield return link;
    }
}
