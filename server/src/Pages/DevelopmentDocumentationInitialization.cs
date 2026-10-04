using Microsoft.EntityFrameworkCore;
using StepWise.Auth;
using StepWise.Data.Extensions;
using StepWise.Data.Models;
using StepWise.Documents;
using StepWise.Prose.Model;
using StepWise.Services;

namespace StepWise.Pages;

public static class DevelopmentDocumentationInitialization
{
    public static async Task InitializeDevelopmentDocumentationAsync(this WebApplication app)
    {
        if (!DevelopmentAuthentication.IsAvailable(app.Environment)) return;

        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<DevelopmentDocumentationProvisioner>().ProvisionAsync();
    }
}

public partial class DevelopmentDocumentationProvisioner(
    StepWiseDbContext db,
    DocService docs,
    PageService pages,
    ILogger<DevelopmentDocumentationProvisioner> logger)
{
    public async Task ProvisionAsync()
    {
        var organization = await db.Orgs.SingleAsync(org => org.Key == DevelopmentAuthentication.OrganizationKey);
        if (await db.Workspaces.AnyAsync(workspace => workspace.OrgId == organization.Id && workspace.Key == "documentation"))
            return;

        var developer = DevelopmentAuthentication.Users.Single(user => user.DisplayName == "Developer");
        var documents = await ReadDocumentsAsync();

        await using var transaction = await db.Database.BeginTransactionAsync();
        var workspace = new Workspace
        {
            OrgId = organization.Id,
            Key = "documentation",
            Name = "Documentation",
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
                AuthorId = developer.Id,
                Name = name,
                Doc = await docs.CreateDoc(organization.Id, developer.Id, workspace.Id, content),
                ItemContainer = new(),
                RankContainerId = workspace.PageContainerId,
                Rank = await db.NextRankAsync(db.Pages, workspace.PageContainerId),
            };
            db.Pages.Add(page);
            await db.SaveChangesAsync();
            await pages.Publish(page, developer.Id);
        }

        await transaction.CommitAsync();
        DocumentationImported(logger, workspace.Id, documents.Count);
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
        Message = "Imported development documentation into workspace {WorkspaceId}: {ImportedCount} pages")]
    private static partial void DocumentationImported(ILogger logger, int workspaceId, int importedCount);
}
