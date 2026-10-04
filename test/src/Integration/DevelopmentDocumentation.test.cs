using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StepWise.Auth;
using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.Prose.Model;
using StepWise.Services;

namespace StepWise.Server.Test;

[Collection(ServerIntegrationCollection.Name)]
public class DevelopmentDocumentationTests(ServerIntegrationFixture fixture)
{
    [Fact]
    public async Task Startup_PackagedReadmes_CreatesPublishedIndexedDocuments()
    {
        using var factory = new CustomWebApplicationFactory<Program>(fixture.ConnectionString, Environments.Development);
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var docs = scope.ServiceProvider.GetRequiredService<DocService>();
        var schema = await docs.GetSchemaAsync("v0");
        var workspace = await DocumentationWorkspaceAsync(db);
        var paths = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "resources", "docs"),
            "README.md", SearchOption.AllDirectories);
        Assert.NotEmpty(paths);
        Assert.Equivalent(new { Name = "Documentation", IsDefault = false }, workspace);

        var pages = await db.Pages.Where(page => page.WorkspaceId == workspace.Id)
            .Include(page => page.Publications).ThenInclude(publication => publication.DocSnapshot)
            .Include(page => page.CurrentPublication).ToListAsync();
        Assert.Equal(paths.Length, pages.Count);
        var developer = DevelopmentAuthentication.Users.Single(user => user.DisplayName == "Developer");
        foreach (var page in pages)
        {
            Assert.Equivalent(new
            {
                workspace.OrgId, WorkspaceId = workspace.Id, AuthorId = developer.Id,
                ParentId = (Guid?)null, WorkflowId = (Guid?)null, RankContainerId = workspace.PageContainerId,
            }, page);
            Assert.NotEqual(workspace.PageContainerId, page.ItemContainerId);
            var publication = Assert.Single(page.Publications);
            Assert.Equal(publication.Id, page.CurrentPublicationId);
            Assert.Equivalent(new { page.OrgId, PageId = page.Id, page.DocId, PublishedById = developer.Id }, publication);

            var doc = await docs.GetLatestDoc(page.DocId);
            Assert.Equivalent(new { page.OrgId, page.WorkspaceId, AuthorId = developer.Id }, doc);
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
        const string editText = "User edit survives documentation initialization.";
        using (var factory = new CustomWebApplicationFactory<Program>(fixture.ConnectionString, Environments.Development))
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
            var docs = scope.ServiceProvider.GetRequiredService<DocService>();
            var workspace = await DocumentationWorkspaceAsync(db);
            var pages = await db.Pages.Where(page => page.WorkspaceId == workspace.Id)
                .Include(page => page.Publications).OrderBy(page => page.Id).ToListAsync();
            Assert.NotEmpty(pages);
            pageIds = pages.Select(page => page.Id).ToArray();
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

        using var restarted = new CustomWebApplicationFactory<Program>(fixture.ConnectionString, Environments.Development);
        await using var restartedScope = restarted.Services.CreateAsyncScope();
        var restartedDb = restartedScope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var restartedDocs = restartedScope.ServiceProvider.GetRequiredService<DocService>();
        var existingWorkspace = await DocumentationWorkspaceAsync(restartedDb);
        var existingPages = await restartedDb.Pages.Where(page => page.WorkspaceId == existingWorkspace.Id)
            .Include(page => page.Publications).OrderBy(page => page.Id).ToListAsync();
        Assert.Equal(pageIds, existingPages.Select(page => page.Id).ToArray());
        Assert.Equivalent(publicationCounts, existingPages.ToDictionary(page => page.Id, page => page.Publications.Count), strict: true);
        var editedDoc = await restartedDocs.GetLatestDoc(documentId);
        Assert.Equal(editText, editedDoc.MakeDoc(await restartedDocs.GetSchemaAsync("v0")).TextContent);
    }

    private static Task<Workspace> DocumentationWorkspaceAsync(StepWiseDbContext db) =>
        db.Workspaces.SingleAsync(workspace => workspace.Key == "documentation" &&
            workspace.Org!.Key == DevelopmentAuthentication.OrganizationKey);
}
