using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.Pages;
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
    public async Task Startup_FreshInstallation_ImportsOnlyForDefaultOrganization()
    {
        using var factory = CreateFactory();
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var orgs = scope.ServiceProvider.GetRequiredService<OrganizationService>();
        var first = await db.Orgs.SingleAsync();
        Assert.Equivalent(new { Name = "Default", Key = "default", EmailDomain = (string?)null }, first);
        await AssertImportedAsync(scope.ServiceProvider, first.Id);

        var second = await orgs.CreateOrg(new() { Name = "Second", Key = "second" });
        Assert.False(await db.Workspaces.AnyAsync(workspace => workspace.OrgId == second.Id && (workspace.Key == "documentation" || workspace.Key == "handbook")));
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
            var first = await db.Orgs.SingleAsync();
            var second = await scope.ServiceProvider.GetRequiredService<OrganizationService>()
                .CreateOrg(new() { Name = "Second", Key = "second" });
            firstId = first.Id;
            secondId = second.Id;
        }

        using var restarted = CreateFactory(autoMigrate: false);
        await using var restartedScope = restarted.Services.CreateAsyncScope();
        var restartedDb = restartedScope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        await AssertImportedAsync(restartedScope.ServiceProvider, firstId);
        Assert.False(await restartedDb.Workspaces.AnyAsync(workspace => workspace.OrgId == secondId && (workspace.Key == "documentation" || workspace.Key == "handbook")));
    }

    private static async Task AssertImportedAsync(IServiceProvider services, int orgId)
    {
        var db = services.GetRequiredService<StepWiseDbContext>();
        var docs = services.GetRequiredService<DocService>();
        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        var schema = await docs.GetSchemaAsync("v0");
        var author = await db.Users.SingleAsync(user => user.UserName == "StepWise");
        Assert.Equivalent(new { OrgId = (int?)null, IsSysAdmin = false, Email = (string?)null, PasswordHash = (string?)null }, author);
        Assert.False(await db.UserOrgMemberships.AnyAsync(membership => membership.UserId == author.Id));
        Assert.Empty(await users.GetRolesAsync(author));
        Assert.Empty(await users.GetLoginsAsync(author));
        var landing = await db.Workspaces.SingleAsync(candidate => candidate.OrgId == orgId && candidate.IsDefault);
        Assert.Equivalent(new { Name = "Default", Key = "default" }, landing);
        foreach (var collection in new[]
        {
            (Key: "documentation", Name: "StepWise Documentation", Directory: "docs", Pattern: "README.md"),
            (Key: "handbook", Name: "StepWise Handbook", Directory: "handbook", Pattern: "*.md"),
        })
        {
            var workspace = await db.Workspaces.SingleAsync(candidate => candidate.Key == collection.Key);
            var directory = Path.Combine(AppContext.BaseDirectory, "resources", collection.Directory);
            var paths = Directory.GetFiles(directory, collection.Pattern, SearchOption.AllDirectories);
            Assert.NotEmpty(paths);
            Assert.Equivalent(new { Name = collection.Name, OrgId = orgId, IsDefault = false }, workspace);

            var pages = await db.Pages.Where(page => page.WorkspaceId == workspace.Id)
                .Include(page => page.Publications).ThenInclude(publication => publication.DocSnapshot)
                .Include(page => page.CurrentPublication).ToListAsync();
            Assert.Equal(paths.Length, pages.Count);
            foreach (var page in pages)
            {
                var parent = pages.SingleOrDefault(candidate => candidate.Id == page.ParentId);
                Assert.Equivalent(new
                {
                    workspace.OrgId, WorkspaceId = workspace.Id, AuthorId = author.Id,
                    WorkflowId = (Guid?)null, RankContainerId = parent?.ItemContainerId ?? workspace.PageContainerId,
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
            if (collection.Key == "handbook")
            {
                await AssertHandbookImagesAsync(db, pages, schema);
                var roots = pages.Where(page => page.ParentId is null).OrderBy(page => page.Rank, StringComparer.Ordinal).ToList();
                Assert.Contains(pages, page => page.ParentId == roots[1].Id);
                Assert.DoesNotContain(pages, page => page.ParentId == roots[0].Id);
                Assert.True(await db.PageFts.AnyAsync(index => index.WorkspaceId == workspace.Id &&
                    index.SearchVector!.Matches(EF.Functions.PlainToTsQuery("english", "handover"))));
            }
        }
    }

    private static async Task AssertHandbookImagesAsync(StepWiseDbContext db, List<Page> pages, Schema schema)
    {
        var guide = pages.Single(page => page.CurrentPublication!.DocSnapshot.DocJson
            .GetProperty("attrs").GetProperty("sourcePath").GetString() == "knowledge/organize-pages.md");
        var attached = await db.DocAttachments.Where(attachment => attachment.DocId == guide.DocId)
            .Select(attachment => attachment.File).ToDictionaryAsync(file => file.Id);
        var published = Node.FromJSON(schema, NodeDto.FromJson(guide.CurrentPublication!.DocSnapshot.DocJson));
        HashSet<Guid> images = [];
        published.Descendants((node, _, _, _) =>
        {
            if (node.Type.Name == "swImage" && node.Attrs["id"]?.GetValue<string>() is { } id)
                images.Add(Guid.Parse(id));
            return true;
        });

        Assert.Equal(images.Order(), attached.Keys.Order());
        Assert.Equal(new[] { "knowledge/media/drag-group.gif", "knowledge/media/nest-group.gif" },
            attached.Values.Select(file => file.Name).Order());
        Assert.All(attached.Values, file => Assert.Equivalent(new { guide.OrgId, MediaType = "image/gif" }, file));
    }

    [Fact]
    public async Task Startup_ExistingDocumentation_PreservesPagesPublicationsAndEdits()
    {
        Guid[] pageIds;
        Dictionary<Guid, int> publicationCounts;
        Guid documentId;
        JsonElement importedAttributes;
        int workspaceId;
        Dictionary<Guid, Guid> authorIds;
        const string editText = "User edit survives documentation initialization.";
        using (var factory = CreateFactory())
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
            var docs = scope.ServiceProvider.GetRequiredService<DocService>();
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
            importedAttributes = doc.Snapshot.DocJson.GetProperty("attrs");
            Assert.NotEmpty(importedAttributes.GetProperty("sourcePath").GetString()!);
            Assert.NotEmpty(importedAttributes.GetProperty("sourceHash").GetString()!);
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

        var editedPage = existingPages.Single(page => page.DocId == documentId);
        var publication = await restartedScope.ServiceProvider.GetRequiredService<PageService>().Publish(editedPage, editedPage.AuthorId);
        var snapshot = await restartedDb.DocSnapshots.AsNoTracking().SingleAsync(snapshot =>
            snapshot.DocId == documentId && snapshot.Version == publication.DocVersion);
        Assert.True(JsonElement.DeepEquals(importedAttributes, snapshot.DocJson.GetProperty("attrs")));
    }

    [Theory]
    [InlineData("documentation", "handbook")]
    [InlineData("handbook", "documentation")]
    public async Task Startup_OneExistingCollection_ImportsMissingCollectionWithoutChangingExisting(string existingKey, string missingKey)
    {
        int existingId;
        int archivedId;
        Guid[] remainingIds;
        using (var factory = CreateFactory())
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
            var existing = await db.Workspaces.SingleAsync(workspace => workspace.Key == existingKey);
            var missing = await db.Workspaces.SingleAsync(workspace => workspace.Key == missingKey);
            existingId = existing.Id;
            archivedId = missing.Id;
            existing.Name = "My edited collection";
            missing.Key = "archived";
            var leaf = await db.Pages.FirstAsync(page => page.WorkspaceId == existing.Id &&
                !db.Pages.Any(child => child.ParentId == page.Id));
            leaf.CurrentPublicationId = null;
            await db.SaveChangesAsync();
            db.Pages.Remove(leaf);
            await db.SaveChangesAsync();
            remainingIds = await db.Pages.Where(page => page.WorkspaceId == existing.Id)
                .OrderBy(page => page.Id).Select(page => page.Id).ToArrayAsync();
        }

        using var restarted = CreateFactory();
        await using var restartedScope = restarted.Services.CreateAsyncScope();
        var restartedDb = restartedScope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var preserved = await restartedDb.Workspaces.SingleAsync(workspace => workspace.Key == existingKey);
        Assert.Equivalent(new { Id = existingId, Name = "My edited collection" }, preserved);
        Assert.Equal(remainingIds, await restartedDb.Pages.Where(page => page.WorkspaceId == existingId)
            .OrderBy(page => page.Id).Select(page => page.Id).ToArrayAsync());
        var imported = await restartedDb.Workspaces.SingleAsync(workspace => workspace.Key == missingKey);
        var archived = await restartedDb.Workspaces.SingleAsync(workspace => workspace.Id == archivedId);
        Assert.Equal($"{archived.Name} (2)", imported.Name);
        Assert.True(await restartedDb.Pages.AnyAsync(page => page.WorkspaceId == imported.Id));
    }

    [Fact]
    public async Task Provision_IndexingFailure_RollsBackBothCollectionsAndCanRetry()
    {
        using var factory = CreateFactory();
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
            var workspaces = await db.Workspaces.Where(workspace => !workspace.IsDefault).ToListAsync();
            foreach (var workspace in workspaces)
            {
                workspace.Key += "-archived";
                workspace.Name += " archived";
            }
            await db.SaveChangesAsync();
            await db.Database.ExecuteSqlRawAsync("""
                CREATE FUNCTION fail_handbook_index() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM workspaces WHERE id = NEW.workspace_id AND key = 'handbook') THEN
                        RAISE EXCEPTION 'Injected handbook indexing failure';
                    END IF;
                    RETURN NEW;
                END;
                $$;
                CREATE TRIGGER fail_handbook_index BEFORE INSERT ON page_fts
                    FOR EACH ROW EXECUTE FUNCTION fail_handbook_index();
                """);
            var pageCount = await db.Pages.CountAsync();
            var docCount = await db.Docs.CountAsync();
            var fileCount = await db.Files.CountAsync();
            var blobCount = await db.LargeObjects.CountAsync();
            var attachmentCount = await db.DocAttachments.CountAsync();
            try
            {
                var failure = await Assert.ThrowsAsync<Npgsql.PostgresException>(() =>
                    scope.ServiceProvider.GetRequiredService<DocumentationProvisioner>().ProvisionAsync());
                Assert.Equal("Injected handbook indexing failure", failure.MessageText);
            }
            finally
            {
                await db.Database.ExecuteSqlRawAsync("DROP TRIGGER fail_handbook_index ON page_fts; DROP FUNCTION fail_handbook_index();");
            }
            db.ChangeTracker.Clear();
            Assert.False(await db.Workspaces.AnyAsync(workspace => workspace.Key == "documentation" || workspace.Key == "handbook"));
            Assert.Equal(pageCount, await db.Pages.CountAsync());
            Assert.Equal(docCount, await db.Docs.CountAsync());
            Assert.Equal(fileCount, await db.Files.CountAsync());
            Assert.Equal(blobCount, await db.LargeObjects.CountAsync());
            Assert.Equal(attachmentCount, await db.DocAttachments.CountAsync());
        }
        await using var retryScope = factory.Services.CreateAsyncScope();
        await retryScope.ServiceProvider.GetRequiredService<DocumentationProvisioner>().ProvisionAsync();
        var retryDb = retryScope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        Assert.Equal(2, await retryDb.Workspaces.CountAsync(workspace => workspace.Key == "documentation" || workspace.Key == "handbook"));
    }

    private static Task<Workspace> DocumentationWorkspaceAsync(StepWiseDbContext db) =>
        db.Workspaces.SingleAsync(workspace => workspace.Key == "documentation");
}
