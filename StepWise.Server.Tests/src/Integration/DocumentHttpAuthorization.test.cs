using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StepWise.Data.Models;
using StepWise.Dto;

namespace StepWise.Server.Tests;

[Collection(ServerIntegrationCollection.Name)]
public class DocumentHttpAuthorizationTests(ServerIntegrationFixture fixture)
{
    private readonly CustomWebApplicationFactory<Program> _factory = fixture.Factory;
    private readonly AuthorizationTestContext _authorization = fixture.Authorization;

    [Fact]
    public async Task GetMaterial_WithMatchingSelectedOrganization_ReturnsDocument()
    {
        var document = await CreateDocumentAsync(
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser.Id,
            "organization-a");
        using var client = CreateClient(_authorization.OrganizationAUser, _authorization.OrganizationAId);

        var response = await client.GetAsync(MaterialPath(document.Id));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("organization-a", json.GetProperty("baseDoc").GetProperty("marker").GetString());
    }

    [Fact]
    public async Task GetMaterial_WithoutSelectedOrganizationClaim_ReturnsForbiddenWithoutDocument()
    {
        var document = await CreateDocumentAsync(
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser.Id,
            "protected-a");
        using var client = CreateClient(_authorization.OrganizationBUser, _authorization.OrganizationAId);

        var response = await client.GetAsync(MaterialPath(document.Id));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.DoesNotContain("protected-a", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task GetMaterial_WithForeignDocumentInAuthorizedSelection_ReturnsNotFoundWithoutDocument()
    {
        var document = await CreateDocumentAsync(
            _authorization.OrganizationBId,
            _authorization.OrganizationBUser.Id,
            "protected-b");
        using var client = CreateClient(_authorization.BothOrganizationsUser, _authorization.OrganizationAId);

        var response = await client.GetAsync(MaterialPath(document.Id));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.DoesNotContain("protected-b", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Publish_WithMatchingRouteAndClaim_PublishesDocument()
    {
        var document = await CreateDocumentAsync(
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser.Id,
            "publish-a",
            isPublished: false);
        using var client = _authorization.CreateClient(_factory, _authorization.OrganizationAUser);

        var response = await client.PostAsync(PublishPath(_authorization.OrganizationAId, document.Id), null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(await IsPublishedAsync(document.Id));
    }

    [Fact]
    public async Task Publish_WithoutRouteOrganizationClaim_DeniesWithoutPublishing()
    {
        var document = await CreateDocumentAsync(
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser.Id,
            "unpublished-a",
            isPublished: false);
        using var client = _authorization.CreateClient(_factory, _authorization.OrganizationBUser);

        var response = await client.PostAsync(PublishPath(_authorization.OrganizationAId, document.Id), null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.False(await IsPublishedAsync(document.Id));
    }

    [Fact]
    public async Task Publish_WithForeignDocumentInAuthorizedRoute_DeniesWithoutPublishing()
    {
        var document = await CreateDocumentAsync(
            _authorization.OrganizationBId,
            _authorization.OrganizationBUser.Id,
            "unpublished-b",
            isPublished: false);
        using var client = _authorization.CreateClient(_factory, _authorization.BothOrganizationsUser);

        var response = await client.PostAsync(PublishPath(_authorization.OrganizationAId, document.Id), null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.False(await IsPublishedAsync(document.Id));
    }

    [Fact]
    public async Task CreateAttachment_WithMatchingRouteAndClaim_DerivesOwnershipFromDocument()
    {
        var document = await CreateDocumentAsync(
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser.Id,
            "attachment-a");
        using var client = _authorization.CreateClient(_factory, _authorization.OrganizationAUser);
        using var content = CreateAttachmentContent(out _);

        var response = await client.PostAsync(
            AttachmentPath(_authorization.OrganizationAId, document.Id),
            content);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var file = Assert.IsType<FileInfoDto>(await response.Content.ReadFromJsonAsync<FileInfoDto>());
        Assert.Equal($"/f/{_authorization.OrganizationAId}/{file.Id}", new Uri(file.Url).AbsolutePath);

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var attachment = await db.DocAttachments.SingleAsync(candidate => candidate.FileId == file.Id);
        Assert.Equivalent(new {
            DocId = document.Id,
            OrgId = _authorization.OrganizationAId,
        }, attachment);
        Assert.Equal(_authorization.OrganizationAId, (await db.Files.FindAsync(file.Id))?.OrgId);
        Assert.True(await db.LargeObjects.AnyAsync(blob => blob.Id == file.Id));
    }

    [Fact]
    public async Task CreateAttachment_WithoutRouteOrganizationClaim_DeniesWithoutStorageChanges()
    {
        var document = await CreateDocumentAsync(
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser.Id,
            "attachment-denied-a");
        using var client = _authorization.CreateClient(_factory, _authorization.OrganizationBUser);
        using var content = CreateAttachmentContent(out var fileName);
        var countsBefore = await GetAttachmentCountsAsync();

        var response = await client.PostAsync(
            AttachmentPath(_authorization.OrganizationAId, document.Id),
            content);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        await AssertNoAttachmentSideEffectsAsync(fileName, countsBefore);
    }

    [Fact]
    public async Task CreateAttachment_WithForeignDocumentInAuthorizedRoute_DeniesWithoutStorageChanges()
    {
        var document = await CreateDocumentAsync(
            _authorization.OrganizationBId,
            _authorization.OrganizationBUser.Id,
            "attachment-denied-b");
        using var client = _authorization.CreateClient(_factory, _authorization.BothOrganizationsUser);
        using var content = CreateAttachmentContent(out var fileName);
        var countsBefore = await GetAttachmentCountsAsync();

        var response = await client.PostAsync(
            AttachmentPath(_authorization.OrganizationAId, document.Id),
            content);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await AssertNoAttachmentSideEffectsAsync(fileName, countsBefore);
    }

    [Fact]
    public async Task CreateAttachment_Unauthenticated_DeniesWithoutStorageChanges()
    {
        var document = await CreateDocumentAsync(
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser.Id,
            "attachment-unauthenticated");
        using var client = _factory.CreateClient();
        using var content = CreateAttachmentContent(out var fileName);
        var countsBefore = await GetAttachmentCountsAsync();

        var response = await client.PostAsync(
            AttachmentPath(_authorization.OrganizationAId, document.Id),
            content);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        await AssertNoAttachmentSideEffectsAsync(fileName, countsBefore);
    }

    private HttpClient CreateClient(AuthorizationTestUser user, int selectedOrganizationId)
    {
        var client = _authorization.CreateClient(_factory, user);
        client.DefaultRequestHeaders.Add("x-sw-org-id", selectedOrganizationId.ToString());
        return client;
    }

    private async Task<Doc> CreateDocumentAsync(
        int organizationId,
        Guid authorId,
        string marker,
        bool isPublished = true)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var workspaceId = await db.Workspaces
            .Where(workspace => workspace.OrgId == organizationId && workspace.IsDefault)
            .Select(workspace => workspace.Id)
            .SingleAsync();
        var document = new Doc {
            OrgId = organizationId,
            WorkspaceId = workspaceId,
            AuthorId = authorId,
        };
        db.Docs.Add(document);
        db.DocSnapshots.Add(new DocSnapshot {
            DocId = document.Id,
            Version = 0,
            IsPublished = isPublished,
            DocJson = JsonSerializer.SerializeToElement(new {
                type = "doc",
                marker,
                content = new[] {new {type = "paragraph"}},
            }),
        });
        await db.SaveChangesAsync();
        return document;
    }

    private async Task<bool> IsPublishedAsync(Guid documentId)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        return await db.DocSnapshots.AnyAsync(snapshot =>
            snapshot.DocId == documentId && snapshot.IsPublished);
    }

    private static ByteArrayContent CreateAttachmentContent(out string fileName)
    {
        fileName = $"document-authorization-{Guid.NewGuid():N}.txt";
        var content = new ByteArrayContent("attachment content"u8.ToArray());
        content.Headers.ContentType = new MediaTypeHeaderValue("text/plain");
        content.Headers.Add("x-sw-filename", fileName);
        return content;
    }

    private async Task<(int Files, int LargeObjects, int Attachments)> GetAttachmentCountsAsync()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        return (
            await db.Files.CountAsync(),
            await db.LargeObjects.CountAsync(),
            await db.DocAttachments.CountAsync());
    }

    private async Task AssertNoAttachmentSideEffectsAsync(
        string fileName,
        (int Files, int LargeObjects, int Attachments) countsBefore)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        Assert.False(await db.Files.AnyAsync(file => file.Name == fileName));
        Assert.Equal(countsBefore.Files, await db.Files.CountAsync());
        Assert.Equal(countsBefore.LargeObjects, await db.LargeObjects.CountAsync());
        Assert.Equal(countsBefore.Attachments, await db.DocAttachments.CountAsync());
    }

    private static string MaterialPath(Guid documentId) => $"/api/v1/docs/{documentId}/material";
    private static string PublishPath(int organizationId, Guid documentId) =>
        $"/api/v1/orgs/{organizationId}/docs/{documentId}/publication";
    private static string AttachmentPath(int organizationId, Guid documentId) =>
        $"/api/v1/orgs/{organizationId}/docs/{documentId}/attachments";
}
