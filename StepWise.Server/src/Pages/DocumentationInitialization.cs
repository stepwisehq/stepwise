using System.IO.Pipelines;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StepWise.Configuration.Options;
using StepWise.Data.Extensions;
using StepWise.Data.Models;
using StepWise.Services;
using StepWise.Services.Storage;

namespace StepWise.Pages;

public static class DocumentationInitialization
{
    public static async Task InitializeDocumentationAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<DocumentationProvisioner>().ProvisionAsync();
    }
}

public partial class DocumentationProvisioner(
    StepWiseDbContext db,
    DocService docs,
    PageService pages,
    FileSystem fileSystem,
    IOptions<StepWiseOptions> options,
    UserManager<ApplicationUser> users,
    ILogger<DocumentationProvisioner> logger)
{
    public async Task ProvisionAsync()
    {
        var organization = await db.Orgs.OrderBy(org => org.Id).FirstOrDefaultAsync();
        if (organization is null) return;

        var workspaces = await db.Workspaces.Where(workspace => workspace.OrgId == organization.Id).ToListAsync();
        var names = workspaces.Select(workspace => workspace.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var legacy = workspaces.SingleOrDefault(workspace =>
            workspace.Key.Equals("documentation", StringComparison.OrdinalIgnoreCase) && workspace.Name == "Documentation");
        if (legacy is not null && names.Add("StepWise Documentation"))
            legacy.Name = "StepWise Documentation";

        List<(Workspace Workspace, Dictionary<string, string> Files)> imports = [];
        foreach (var (key, title, directory) in new[]
        {
            ("documentation", "StepWise Documentation", "docs"),
            ("handbook", "StepWise Handbook", "handbook"),
        })
        {
            if (workspaces.Any(workspace => workspace.Key.Equals(key, StringComparison.OrdinalIgnoreCase))) continue;

            var name = title;
            for (var suffix = 2; !names.Add(name); suffix++)
                name = $"{title} ({suffix})";

            var workspace = new Workspace
            {
                OrgId = organization.Id,
                Key = key,
                Name = name,
                IsDefault = false,
                PageContainer = new(),
            };
            imports.Add((workspace, await ReadDocumentsAsync(directory)));
        }

        if (imports.Count == 0)
        {
            if (legacy is not null) await db.SaveChangesAsync();
            return;
        }

        await using var transaction = await db.Database.UseExistingOrNewTransaction();
        var author = await EnsureAuthorAsync();
        foreach (var (workspace, files) in imports)
            await ImportAsync(workspace, files, author.Id);

        await (transaction?.CommitAsync() ?? Task.CompletedTask);
        foreach (var (workspace, files) in imports)
            DocumentationImported(logger, workspace.Id, files.Count);
    }

    private async Task ImportAsync(Workspace workspace, Dictionary<string, string> files, Guid authorId)
    {
        db.Workspaces.Add(workspace);
        await db.SaveChangesAsync();

        var imageFiles = workspace.Key == "handbook" ? await ImportImagesAsync(workspace) : [];
        var documents = MarkdownImport.Plan(await docs.GetSchemaAsync("v0"), files,
            pageId => PagesFeature.PageViewPath(options.Value.UiBaseUrl, workspace.OrgId, workspace.Id, pageId),
            path => imageFiles.GetValueOrDefault(path)?.Id);
        Dictionary<Guid, Guid> childContainers = [];
        foreach (var document in documents)
        {
            var containerId = document.ParentId is Guid parentId
                ? childContainers[parentId]
                : workspace.PageContainerId;
            var doc = await docs.CreateDoc(workspace.OrgId, authorId, workspace.Id, document.Content);
            foreach (var path in document.ImagePaths)
                doc.Attach(imageFiles[path], authorId);

            var page = new Page
            {
                Id = document.Id,
                ParentId = document.ParentId,
                OrgId = workspace.OrgId,
                Workspace = workspace,
                AuthorId = authorId,
                Name = document.Name,
                Doc = doc,
                ItemContainer = new(),
                RankContainerId = containerId,
                Rank = await db.NextRankAsync(db.Pages, containerId),
            };
            db.Pages.Add(page);
            await db.SaveChangesAsync();
            await pages.Publish(page, authorId);
            childContainers.Add(page.Id, page.ItemContainerId);
        }
    }

    private async Task<Dictionary<string, Blob>> ImportImagesAsync(Workspace workspace)
    {
        var directory = Path.Combine(AppContext.BaseDirectory, "resources", "handbook");
        Dictionary<string, Blob> images = [];
        foreach (var path in Directory.GetFiles(directory, "*.gif", SearchOption.AllDirectories))
        {
            var relativePath = Path.GetRelativePath(directory, path).Replace('\\', '/');
            await using var stream = File.OpenRead(path);
            var reader = PipeReader.Create(stream, new(leaveOpen: true));
            try
            {
                var file = await fileSystem.SaveAsync(new()
                {
                    OrgId = workspace.OrgId,
                    ContainerName = $"handbook-{workspace.Id}",
                    Name = relativePath,
                    MediaType = "image/gif",
                    Size = stream.Length
                }, reader);
                images.Add(relativePath, file);
            }
            finally
            {
                await reader.CompleteAsync();
            }
        }
        return images;
    }

    private async Task<ApplicationUser> EnsureAuthorAsync()
    {
        const string authorId = "6b57bf14-f7ad-41b5-9c1d-dadbb9b3a42a";
        var author = await users.FindByIdAsync(authorId);
        if (author is not null) return author;

        author = new() { Id = Guid.Parse(authorId), UserName = "StepWise", OrgId = null };
        var result = await users.CreateAsync(author);
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(error => $"{error.Code}: {error.Description}"));
            throw new InvalidOperationException($"Could not create documentation author: {errors}");
        }
        return author;
    }

    private static async Task<Dictionary<string, string>> ReadDocumentsAsync(string collection)
    {
        var directory = Path.Combine(AppContext.BaseDirectory, "resources", collection);
        if (!Directory.Exists(directory))
            throw new InvalidOperationException($"Packaged {collection} is missing.");

        var paths = Directory.GetFiles(directory, "*.md", SearchOption.AllDirectories);
        if (paths.Length == 0)
            throw new InvalidOperationException($"Packaged {collection} contains no Markdown files.");

        Dictionary<string, string> files = [];
        foreach (var path in paths)
            files.Add(Path.GetRelativePath(directory, path).Replace('\\', '/'), await File.ReadAllTextAsync(path));
        return files;
    }

    [LoggerMessage(Level = LogLevel.Information,
        Message = "Imported documentation into workspace {WorkspaceId}: {ImportedCount} pages")]
    private static partial void DocumentationImported(ILogger logger, int workspaceId, int importedCount);
}
