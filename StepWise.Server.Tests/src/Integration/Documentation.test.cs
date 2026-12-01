using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.Prose.Model;
using StepWise.Services;

namespace StepWise.Server.Tests;

public class DocumentationTests : IAsyncLifetime
{
    private AspirePostgres database = null!;

    public async Task InitializeAsync() => database = await AspirePostgres.StartAsync();
    public async Task DisposeAsync()
    {
        if (database is not null) await database.DisposeAsync();
    }

    private WebApplicationFactory<Program> CreateFactory(string environment = "Production", bool autoMigrate = true) =>
        new CustomWebApplicationFactory<Program>(database.ConnectionString, environment)
            .WithWebHostBuilder(builder => builder.UseSetting("Data:AutoMigrate", autoMigrate.ToString()));

    [Fact]
    public async Task CreateOrg_FreshInstallation_ImportsOnlyForFirstOrganizationInCallerTransaction()
    {
        using var factory = CreateFactory();
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var orgs = scope.ServiceProvider.GetRequiredService<OrganizationService>();
        Assert.False(await db.Orgs.AnyAsync());
        Assert.False(await db.Users.AnyAsync());

        await using (var transaction = await db.Database.BeginTransactionAsync())
        {
            var first = await orgs.CreateOrg(new() { Name = "First", Key = "first" });
            Assert.Same(transaction, db.Database.CurrentTransaction);
            await AssertImportedAsync(scope.ServiceProvider, first.Id);
            await transaction.CommitAsync();
        }

        var second = await orgs.CreateOrg(new() { Name = "Second", Key = "second" });
        Assert.False(await db.Workspaces.AnyAsync(workspace => workspace.OrgId == second.Id && workspace.Key == "documentation"));
        Assert.True(await db.Workspaces.AnyAsync(workspace => workspace.OrgId == second.Id && workspace.IsDefault));
    }

    [Fact]
    public async Task Startup_Development_ImportsWithIndependentAttribution()
    {
        using var factory = CreateFactory(Environments.Development);
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        await AssertImportedAsync(scope.ServiceProvider, await db.Orgs.MinAsync(org => org.Id));
    }

    [Fact]
    public async Task Startup_ExistingOrganizations_ImportsOnlyForFirstWithAutomaticMigrationsDisabled()
    {
        int firstId;
        int secondId;
        using (var factory = CreateFactory())
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
            var first = new Organization { Name = "Existing first", Key = "existing-first" };
            var second = new Organization { Name = "Existing second", Key = "existing-second" };
            db.Orgs.AddRange(first, second);
            await db.SaveChangesAsync();
            var orgs = scope.ServiceProvider.GetRequiredService<OrganizationService>();
            await orgs.CreateDefaultWorkspace(first);
            await orgs.CreateDefaultWorkspace(second);
            firstId = Math.Min(first.Id, second.Id);
            secondId = Math.Max(first.Id, second.Id);
        }

        using var restarted = CreateFactory(autoMigrate: false);
        await using var restartedScope = restarted.Services.CreateAsyncScope();
        var restartedDb = restartedScope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        await AssertImportedAsync(restartedScope.ServiceProvider, firstId);
        Assert.False(await restartedDb.Workspaces.AnyAsync(workspace => workspace.OrgId == secondId && workspace.Key == "documentation"));
    }

    private static async Task AssertImportedAsync(IServiceProvider services, int orgId)
    {
        var db = services.GetRequiredService<StepWiseDbContext>();
        var docs = services.GetRequiredService<DocService>();
        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        var schema = await docs.GetSchemaAsync("v0");
        var workspace = await DocumentationWorkspaceAsync(db);
        Assert.Equal(orgId, workspace.OrgId);
        var author = await db.Users.SingleAsync(user => user.UserName == "StepWise");
        Assert.Equivalent(new { OrgId = (int?)null, IsSysAdmin = false, Email = (string?)null, PasswordHash = (string?)null }, author);
        Assert.False(await db.UserOrgMemberships.AnyAsync(membership => membership.UserId == author.Id));
        Assert.Empty(await users.GetRolesAsync(author));
        Assert.Empty(await users.GetLoginsAsync(author));
        var landing = await db.Workspaces.SingleAsync(candidate => candidate.OrgId == orgId && candidate.IsDefault);
        Assert.Equivalent(new { Name = "Default", Key = "default" }, landing);
        var paths = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "resources", "docs"),
            "README.md", SearchOption.AllDirectories);
        Assert.NotEmpty(paths);
        Assert.Equivalent(new { Name = "StepWise Documentation", IsDefault = false }, workspace);

        var pages = await db.Pages.Where(page => page.WorkspaceId == workspace.Id)
            .Include(page => page.Publications).ThenInclude(publication => publication.DocSnapshot)
            .Include(page => page.CurrentPublication).ToListAsync();
        Assert.Equal(paths.Length, pages.Count);
        foreach (var page in pages)
        {
            Assert.Equivalent(new
            {
                workspace.OrgId, WorkspaceId = workspace.Id, AuthorId = author.Id,
                ParentId = (Guid?)null, WorkflowId = (Guid?)null, RankContainerId = workspace.PageContainerId,
            }, page);
            Assert.NotEqual(workspace.PageContainerId, page.ItemContainerId);
            var publication = Assert.Single(page.Publications);
            Assert.Equal(publication.Id, page.CurrentPublicationId);
            Assert.Equivalent(new { page.OrgId, PageId = page.Id, page.DocId, PublishedById = author.Id }, publication);

            var doc = await docs.GetLatestDoc(page.DocId);
            Assert.Equivalent(new { page.OrgId, page.WorkspaceId, AuthorId = author.Id }, doc);
            var document = doc.MakeDoc(schema);
            Assert.Equal("doc", document.Type.Name);
            document.Check();
            Node.FromJSON(schema, NodeDto.FromJson(publication.DocSnapshot.DocJson)).Check();
            var index = await db.PageFts.SingleAsync(index => index.PageId == page.Id);
            Assert.Equivalent(new
            {
                page.OrgId, page.WorkspaceId, PageId = page.Id, IsRunbook = false,
                IndexedDocVersion = (int?)publication.DocVersion,
            }, index);
        }
    }

    [Fact]
    public async Task Startup_ExistingDocumentation_PreservesPagesPublicationsAndEdits()
    {
        Guid[] pageIds;
        Dictionary<Guid, int> publicationCounts;
        Guid documentId;
        int workspaceId;
        Dictionary<Guid, Guid> authorIds;
        const string editText = "User edit survives documentation initialization.";
        using (var factory = CreateFactory())
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
            var docs = scope.ServiceProvider.GetRequiredService<DocService>();
            await scope.ServiceProvider.GetRequiredService<OrganizationService>()
                .CreateOrg(new() { Name = "First", Key = "first" });
            var workspace = await DocumentationWorkspaceAsync(db);
            workspaceId = workspace.Id;
            workspace.Name = "Documentation";
            await db.SaveChangesAsync();
            var pages = await db.Pages.Where(page => page.WorkspaceId == workspace.Id)
                .Include(page => page.Publications).OrderBy(page => page.Id).ToListAsync();
            Assert.NotEmpty(pages);
            pageIds = pages.Select(page => page.Id).ToArray();
            authorIds = pages.ToDictionary(page => page.Id, page => page.AuthorId);
            publicationCounts = pages.ToDictionary(page => page.Id, page => page.Publications.Count);
            var page = pages.First();
            documentId = page.DocId;
            var doc = await docs.GetLatestDoc(documentId);
            var document = doc.MakeDoc(await docs.GetSchemaAsync("v0"));
            await docs.Commit(new CommitDto
            {
                DocId = documentId,
                Version = doc.Version,
                Ref = $"documentation-edit-{Guid.NewGuid():N}",
                Steps = JsonSerializer.SerializeToElement(new[]
                {
                    new
                    {
                        stepType = "replace", from = 0, to = document.Content.Size,
                        slice = new
                        {
                            content = new[] { new { type = "paragraph", content = new[] { new { type = "text", text = editText } } } },
                            openStart = 0, openEnd = 0,
                        },
                    },
                }),
            }, page.AuthorId);
        }

        using var restarted = CreateFactory();
        await using var restartedScope = restarted.Services.CreateAsyncScope();
        var restartedDb = restartedScope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var restartedDocs = restartedScope.ServiceProvider.GetRequiredService<DocService>();
        var existingWorkspace = await DocumentationWorkspaceAsync(restartedDb);
        var existingPages = await restartedDb.Pages.Where(page => page.WorkspaceId == existingWorkspace.Id)
            .Include(page => page.Publications).OrderBy(page => page.Id).ToListAsync();
        Assert.Equivalent(new { Id = workspaceId, Name = "StepWise Documentation" }, existingWorkspace);
        Assert.Equivalent(authorIds, existingPages.ToDictionary(page => page.Id, page => page.AuthorId), strict: true);
        Assert.Equal(pageIds, existingPages.Select(page => page.Id).ToArray());
        Assert.Equivalent(publicationCounts, existingPages.ToDictionary(page => page.Id, page => page.Publications.Count), strict: true);
        var editedDoc = await restartedDocs.GetLatestDoc(documentId);
        Assert.Equal(editText, editedDoc.MakeDoc(await restartedDocs.GetSchemaAsync("v0")).TextContent);
    }

    [Fact]
    public async Task Startup_EmptyDocumentationWithCustomName_TreatsWorkspaceAsCompletionMarker()
    {
        int workspaceId;
        using (var factory = CreateFactory())
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
            var organization = new Organization { Name = "Existing", Key = "existing" };
            var workspace = new Workspace { Org = organization, Key = "documentation", Name = "Our handbook", PageContainer = new() };
            db.Workspaces.Add(workspace);
            await db.SaveChangesAsync();
            workspaceId = workspace.Id;
        }

        using var restarted = CreateFactory();
        await using var restartedScope = restarted.Services.CreateAsyncScope();
        var restartedDb = restartedScope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        Assert.Equivalent(new { Id = workspaceId, Name = "Our handbook" }, await DocumentationWorkspaceAsync(restartedDb));
        Assert.False(await restartedDb.Pages.AnyAsync());
        Assert.False(await restartedDb.Users.AnyAsync());
    }

    private static Task<Workspace> DocumentationWorkspaceAsync(StepWiseDbContext db) =>
        db.Workspaces.SingleAsync(workspace => workspace.Key == "documentation");
}
