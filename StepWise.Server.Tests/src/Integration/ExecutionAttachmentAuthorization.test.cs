using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StepWise.Data.Models;

namespace StepWise.Server.Tests;

[Collection(ServerIntegrationCollection.Name)]
public class ExecutionAttachmentAuthorizationTests(ServerIntegrationFixture fixture)
{
    private readonly CustomWebApplicationFactory<Program> _factory = fixture.Factory;
    private readonly AuthorizationTestContext _authorization = fixture.Authorization;

    [Fact]
    public async Task ExecutionAttachment_WithMatchingRouteAndExecution_CreatesAndListsAttachment()
    {
        var executionId = await CreateTaskExecutionAsync(
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser,
            "execution-attachment-a");
        using var client = _authorization.CreateClient(_factory, _authorization.OrganizationAUser);
        using var content = CreateAttachmentContent(out var fileName);

        var response = await client.PostAsync(
            AttachmentPath(_authorization.OrganizationAId, executionId),
            content);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var attachment = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(_authorization.OrganizationAId, attachment.GetProperty("orgId").GetInt32());
        Assert.Equal(executionId, attachment.GetProperty("executionId").GetGuid());
        Assert.Equal(JsonValueKind.Null, attachment.GetProperty("stepId").ValueKind);
        var file = attachment.GetProperty("file");
        var fileId = file.GetProperty("id").GetGuid();
        Assert.EndsWith(fileName, file.GetProperty("name").GetString());
        Assert.Equal(
            $"/f/{_authorization.OrganizationAId}/{fileId}",
            new Uri(file.GetProperty("url").GetString()!).AbsolutePath);

        var listResponse = await client.GetAsync(
            AttachmentPath(_authorization.OrganizationAId, executionId));

        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var listed = await listResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, listed.GetArrayLength());
        Assert.Equal(attachment.GetProperty("id").GetGuid(), listed[0].GetProperty("id").GetGuid());
        await AssertStoredOwnershipAsync(fileId, executionId, null, _authorization.OrganizationAId);
    }

    [Fact]
    public async Task StepAttachment_WithMatchingExecutionAndStep_CreatesAndListsAttachment()
    {
        var executionId = await CreateTaskExecutionAsync(
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser,
            "step-attachment-a");
        var stepId = await GetSingleStepIdAsync(executionId);
        using var client = _authorization.CreateClient(_factory, _authorization.OrganizationAUser);
        using var content = CreateAttachmentContent(out _);

        var response = await client.PostAsync(
            StepAttachmentPath(_authorization.OrganizationAId, executionId, stepId),
            content);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var attachment = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(stepId, attachment.GetProperty("stepId").GetGuid());
        var fileId = attachment.GetProperty("file").GetProperty("id").GetGuid();

        var listResponse = await client.GetAsync(
            StepAttachmentPath(_authorization.OrganizationAId, executionId, stepId));

        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var listed = await listResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, listed.GetArrayLength());
        await AssertStoredOwnershipAsync(fileId, executionId, stepId, _authorization.OrganizationAId);
    }

    [Fact]
    public async Task CreateAttachment_WithForeignExecutionInAuthorizedRoute_DeniesWithoutStorageSideEffects()
    {
        var executionId = await CreateTaskExecutionAsync(
            _authorization.OrganizationBId,
            _authorization.OrganizationBUser,
            "execution-attachment-b");
        using var client = _authorization.CreateClient(_factory, _authorization.BothOrganizationsUser);
        using var content = CreateAttachmentContent(out var fileName);
        var before = await GetStorageCountsAsync();

        var response = await client.PostAsync(
            AttachmentPath(_authorization.OrganizationAId, executionId),
            content);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await AssertNoStorageSideEffectsAsync(fileName, before);
    }

    [Fact]
    public async Task CreateStepAttachment_WithStepFromAnotherExecution_DeniesWithoutStorageSideEffects()
    {
        var executionId = await CreateTaskExecutionAsync(
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser,
            "step-attachment-parent-a");
        var otherExecutionId = await CreateTaskExecutionAsync(
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser,
            "step-attachment-other-a");
        var otherStepId = await GetSingleStepIdAsync(otherExecutionId);
        using var client = _authorization.CreateClient(_factory, _authorization.OrganizationAUser);
        using var content = CreateAttachmentContent(out var fileName);
        var before = await GetStorageCountsAsync();

        var response = await client.PostAsync(
            StepAttachmentPath(_authorization.OrganizationAId, executionId, otherStepId),
            content);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await AssertNoStorageSideEffectsAsync(fileName, before);
    }

    [Fact]
    public async Task CreateAttachment_WithMissingExecution_DeniesWithoutStorageSideEffects()
    {
        using var client = _authorization.CreateClient(_factory, _authorization.OrganizationAUser);
        using var content = CreateAttachmentContent(out var fileName);
        var before = await GetStorageCountsAsync();

        var response = await client.PostAsync(
            AttachmentPath(_authorization.OrganizationAId, Guid.NewGuid()),
            content);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await AssertNoStorageSideEffectsAsync(fileName, before);
    }

    [Fact]
    public async Task CreateAttachment_WithoutRouteOrganizationClaim_DeniesWithoutStorageSideEffects()
    {
        var executionId = await CreateTaskExecutionAsync(
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser,
            "execution-attachment-a");
        using var client = _authorization.CreateClient(_factory, _authorization.OrganizationBUser);
        using var content = CreateAttachmentContent(out var fileName);
        var before = await GetStorageCountsAsync();

        var response = await client.PostAsync(
            AttachmentPath(_authorization.OrganizationAId, executionId),
            content);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        await AssertNoStorageSideEffectsAsync(fileName, before);
    }

    [Fact]
    public async Task CreateAttachment_Unauthenticated_DeniesWithoutStorageSideEffects()
    {
        var executionId = await CreateTaskExecutionAsync(
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser,
            "execution-attachment-a");
        using var client = _factory.CreateClient();
        using var content = CreateAttachmentContent(out var fileName);
        var before = await GetStorageCountsAsync();

        var response = await client.PostAsync(
            AttachmentPath(_authorization.OrganizationAId, executionId),
            content);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        await AssertNoStorageSideEffectsAsync(fileName, before);
    }

    [Fact]
    public async Task ListAttachments_WithForeignExecution_DeniesMalformedAttachmentDisclosure()
    {
        var executionId = await CreateTaskExecutionAsync(
            _authorization.OrganizationBId,
            _authorization.OrganizationBUser,
            "execution-attachment-b");
        var created = await CreateAttachmentAsync(
            _authorization.OrganizationBId,
            executionId,
            _authorization.OrganizationBUser);
        await SetAttachmentOrganizationAsync(created.AttachmentId, _authorization.OrganizationAId);
        using var client = _authorization.CreateClient(_factory, _authorization.BothOrganizationsUser);
        var before = await GetStorageCountsAsync();

        var response = await client.GetAsync(
            AttachmentPath(_authorization.OrganizationAId, executionId));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.DoesNotContain(created.FileName, await response.Content.ReadAsStringAsync());
        Assert.Equal(before, await GetStorageCountsAsync());
    }

    [Fact]
    public async Task ListStepAttachments_WithStepFromAnotherExecution_DeniesWithoutDisclosure()
    {
        var executionId = await CreateTaskExecutionAsync(
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser,
            "step-list-parent-a");
        var otherExecutionId = await CreateTaskExecutionAsync(
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser,
            "step-list-other-a");
        var otherStepId = await GetSingleStepIdAsync(otherExecutionId);
        var created = await CreateAttachmentAsync(
            _authorization.OrganizationAId,
            otherExecutionId,
            _authorization.OrganizationAUser,
            otherStepId);
        using var client = _authorization.CreateClient(_factory, _authorization.OrganizationAUser);
        var before = await GetStorageCountsAsync();

        var response = await client.GetAsync(
            StepAttachmentPath(_authorization.OrganizationAId, executionId, otherStepId));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.DoesNotContain(created.FileName, await response.Content.ReadAsStringAsync());
        Assert.Equal(before, await GetStorageCountsAsync());
    }

    private Task<Guid> CreateTaskExecutionAsync(
        int organizationId,
        AuthorizationTestUser user,
        string name) =>
        AuthorizationTestExecutions.CreateAsync(
            _factory,
            _authorization,
            organizationId,
            user,
            name,
            AuthorizationTestWorkflows.TaskSpec());

    private async Task<Guid> GetSingleStepIdAsync(Guid executionId)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        return await db.RunSteps
            .Where(step => step.RunId == executionId)
            .Select(step => step.Id)
            .SingleAsync();
    }

    private async Task<CreatedAttachment> CreateAttachmentAsync(
        int organizationId,
        Guid executionId,
        AuthorizationTestUser user,
        Guid? stepId = null)
    {
        using var client = _authorization.CreateClient(_factory, user);
        using var content = CreateAttachmentContent(out var fileName);
        var path = stepId is Guid selectedStepId
            ? StepAttachmentPath(organizationId, executionId, selectedStepId)
            : AttachmentPath(organizationId, executionId);
        var response = await client.PostAsync(path, content);
        response.EnsureSuccessStatusCode();
        var attachment = await response.Content.ReadFromJsonAsync<JsonElement>();
        return new(
            attachment.GetProperty("id").GetGuid(),
            fileName);
    }

    private async Task SetAttachmentOrganizationAsync(Guid attachmentId, int organizationId)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        await db.RunAttachments
            .Where(attachment => attachment.Id == attachmentId)
            .ExecuteUpdateAsync(update => update.SetProperty(
                attachment => attachment.OrgId,
                organizationId));
    }

    private async Task AssertStoredOwnershipAsync(
        Guid fileId,
        Guid executionId,
        Guid? stepId,
        int organizationId)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var attachment = await db.RunAttachments.SingleAsync(candidate => candidate.FileId == fileId);
        Assert.Equivalent(new {
            OrgId = organizationId,
            RunId = executionId,
            StepId = stepId,
        }, attachment);
        Assert.Equal(organizationId, (await db.Files.FindAsync(fileId))?.OrgId);
        Assert.True(await db.LargeObjects.AnyAsync(blob => blob.Id == fileId));
    }

    private static ByteArrayContent CreateAttachmentContent(out string fileName)
    {
        fileName = $"execution-authorization-{Guid.NewGuid():N}.txt";
        var content = new ByteArrayContent("protected execution attachment"u8.ToArray());
        content.Headers.ContentType = new MediaTypeHeaderValue("text/plain");
        content.Headers.Add("x-sw-filename", fileName);
        return content;
    }

    private async Task<StorageCounts> GetStorageCountsAsync()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        return new(
            await db.Files.CountAsync(),
            await db.LargeObjects.CountAsync(),
            await db.RunAttachments.CountAsync());
    }

    private async Task AssertNoStorageSideEffectsAsync(string fileName, StorageCounts before)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        Assert.False(await db.Files.AnyAsync(file => file.Name.EndsWith(fileName)));
        Assert.Equal(before, new StorageCounts(
            await db.Files.CountAsync(),
            await db.LargeObjects.CountAsync(),
            await db.RunAttachments.CountAsync()));
    }

    private static string AttachmentPath(int organizationId, Guid executionId) =>
        $"/api/v1/orgs/{organizationId}/executions/{executionId}/attachments";

    private static string StepAttachmentPath(int organizationId, Guid executionId, Guid stepId) =>
        $"/api/v1/orgs/{organizationId}/executions/{executionId}/steps/{stepId}/attachments";

    private sealed record CreatedAttachment(Guid AttachmentId, string FileName);
    private sealed record StorageCounts(int Files, int LargeObjects, int Attachments);
}
