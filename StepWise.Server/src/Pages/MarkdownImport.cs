using System.Security.Cryptography;
using System.Text;
using StepWise.Documents;
using StepWise.Prose.Model;

namespace StepWise.Pages;

internal static class MarkdownImport
{
    internal record Page(Guid Id, Guid? ParentId, string Name, Node Content, string Path, HashSet<string> ImagePaths);

    internal static List<Page> Plan(Schema schema, Dictionary<string, string> files, Func<Guid, string> pagePath,
        Func<string, Guid?>? imageId = null)
    {
        var ids = files.Keys.ToDictionary(path => path, _ => Guid.CreateVersion7(), StringComparer.Ordinal);
        var children = files.Keys.OrderBy(path => path != "README.md")
            .ThenBy(path => path, StringComparer.Ordinal)
            .ToLookup(path => FindParent(path, files), StringComparer.Ordinal);
        List<Page> pages = [];

        void AddChildren(string? parent, int depth)
        {
            foreach (var path in children[parent])
            {
                if (depth > 3)
                    throw new InvalidOperationException($"Markdown page hierarchy exceeds three levels: {path}");

                var markdown = files[path];
                var sourceHash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(markdown)));
                HashSet<string> imagePaths = [];
                Guid? ResolveImage(string url)
                {
                    var imagePath = ResolvePath(path, url);
                    if (imagePath is null || imageId?.Invoke(imagePath) is not Guid id) return null;
                    imagePaths.Add(imagePath);
                    return id;
                }

                var parser = new MarkdownDocumentParser(schema, url => ResolveLink(path, url, ids, pagePath), ResolveImage);
                var content = parser.Parse(markdown, new()
                {
                    ["sourcePath"] = path,
                    ["sourceHash"] = sourceHash
                });
                pages.Add(new(ids[path], parent is null ? null : ids[parent], Title(path, content), content, path, imagePaths));
                AddChildren(path, depth + 1);
            }
        }

        AddChildren(null, 1);
        return pages;
    }

    private static string Title(string path, Node content)
    {
        var heading = content.Content.Content.FirstOrDefault(node =>
            node.Type.Name == "heading" && node.Attrs["level"]!.GetValue<int>() == 1)?.TextContent;
        if (!string.IsNullOrWhiteSpace(heading)) return heading;

        var stem = Path.GetFileNameWithoutExtension(path);
        var fallback = stem == "README" ? Path.GetFileName(DirectoryOf(path)) : stem;
        return string.IsNullOrEmpty(fallback) ? "Introduction" : fallback.Replace('-', ' ').Replace('_', ' ');
    }

    private static string? FindParent(string path, Dictionary<string, string> files)
    {
        var directory = DirectoryOf(path);
        if (Path.GetFileName(path) == "README.md") directory = DirectoryOf(directory);
        while (directory.Length > 0)
        {
            var candidate = $"{directory}/README.md";
            if (files.ContainsKey(candidate)) return candidate;
            directory = DirectoryOf(directory);
        }
        return null;
    }

    private static string ResolveLink(string source, string url, Dictionary<string, Guid> ids, Func<Guid, string> pagePath)
    {
        var path = ResolvePath(source, url);
        if (path is null || !ids.TryGetValue(path, out var id)) return url;
        var suffix = url.IndexOfAny(['?', '#']);
        return pagePath(id) + (suffix < 0 ? "" : url[suffix..]);
    }

    internal static string? ResolvePath(string source, string url)
    {
        if (url.Length == 0 || url[0] is '/' or '#' || Uri.TryCreate(url, UriKind.Absolute, out _)) return null;
        var suffix = url.IndexOfAny(['?', '#']);
        var destination = Uri.UnescapeDataString(suffix < 0 ? url : url[..suffix]);

        List<string> segments = [];
        foreach (var segment in $"{DirectoryOf(source)}/{destination}".Split('/'))
        {
            if (segment is "" or ".") continue;
            if (segment == "..")
            {
                if (segments.Count == 0) return null;
                segments.RemoveAt(segments.Count - 1);
            }
            else segments.Add(segment);
        }
        return string.Join('/', segments);
    }

    private static string DirectoryOf(string path)
    {
        var separator = path.LastIndexOf('/');
        return separator < 0 ? "" : path[..separator];
    }
}
