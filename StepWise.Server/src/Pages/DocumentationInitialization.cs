using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using StepWise.Data.Extensions;
using StepWise.Data.Models;
using StepWise.Documents;
using StepWise.Prose.Model;
using StepWise.Services;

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
    UserManager<ApplicationUser> users,
    ILogger<DocumentationProvisioner> logger)
{
    public async Task ProvisionAsync()
    {
        var organization = await db.Orgs.OrderBy(org => org.Id).FirstOrDefaultAsync();
        if (organization is null) return;

        var existingWorkspace = await db.Workspaces.SingleOrDefaultAsync(workspace =>
            workspace.OrgId == organization.Id && workspace.Key == "documentation");
        if (existingWorkspace is not null)
        {
            if (existingWorkspace.Name == "Documentation")
            {
                existingWorkspace.Name = "StepWise Documentation";
                await db.SaveChangesAsync();
            }
            return;
        }

        var documents = await ReadDocumentsAsync();
        await using var transaction = await db.Database.UseExistingOrNewTransaction();
        var author = await EnsureAuthorAsync();
        var workspace = new Workspace
        {
            OrgId = organization.Id,
            Key = "documentation",
            Name = "StepWise Documentation",
            IsDefault = false,
            PageContainer = new(),
        };
        db.Workspaces.Add(workspace);
        await db.SaveChangesAsync();

        foreach (var (name, content) in documents)
        {
            var page = new Page
            {
                OrgId = organization.Id,
                Workspace = workspace,
                AuthorId = author.Id,
                Name = name,
                Doc = await docs.CreateDoc(organization.Id, author.Id, workspace.Id, content),
                ItemContainer = new(),
                RankContainerId = workspace.PageContainerId,
                Rank = await db.NextRankAsync(db.Pages, workspace.PageContainerId),
            };
            db.Pages.Add(page);
            await db.SaveChangesAsync();
            await pages.Publish(page, author.Id);
        }

        await (transaction?.CommitAsync() ?? Task.CompletedTask);
        DocumentationImported(logger, workspace.Id, documents.Count);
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

    private async Task<List<(string Name, Node Content)>> ReadDocumentsAsync()
    {
        var directory = Path.Combine(AppContext.BaseDirectory, "resources", "docs");
        if (!Directory.Exists(directory))
            throw new InvalidOperationException("Packaged documentation is missing.");

        var paths = Directory.GetFiles(directory, "README.md", SearchOption.AllDirectories)
            .OrderBy(path => Path.GetRelativePath(directory, path) != "README.md")
            .ThenBy(path => Path.GetRelativePath(directory, path), StringComparer.Ordinal)
            .ToList();
        if (paths.Count == 0)
            throw new InvalidOperationException("Packaged documentation contains no READMEs.");

        var parser = new MarkdownDocumentParser(await docs.GetSchemaAsync("v0"));
        List<(string Name, Node Content)> documents = [];
        foreach (var path in paths)
        {
            var content = parser.Parse(await File.ReadAllTextAsync(path));
            var heading = content.Content.Content.FirstOrDefault(node => node.Type.Name == "heading")?.TextContent;
            var fallback = Path.GetRelativePath(directory, path) == "README.md"
                ? "StepWise"
                : Path.GetFileName(Path.GetDirectoryName(path))!;
            documents.Add((string.IsNullOrWhiteSpace(heading) ? fallback : heading, content));
        }
        return documents;
    }

    [LoggerMessage(Level = LogLevel.Information,
        Message = "Imported documentation into workspace {WorkspaceId}: {ImportedCount} pages")]
    private static partial void DocumentationImported(ILogger logger, int workspaceId, int importedCount);
}
