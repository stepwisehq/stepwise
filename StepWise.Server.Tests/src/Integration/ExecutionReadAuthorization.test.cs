using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StepWise.Data.Models;
using StepWise.Orchestration;

namespace StepWise.Server.Tests;

[Collection(ServerIntegrationCollection.Name)]
public class ExecutionReadAuthorizationTests(ServerIntegrationFixture fixture)
{
    private readonly CustomWebApplicationFactory<Program> _factory = fixture.Factory;
    private readonly AuthorizationTestContext _authorization = fixture.Authorization;

    [Fact]
    public async Task GetExecution_WithMatchingSelectedOrganization_ReturnsExecution()
    {
        var (execution, workflow) = await CreateExecutionAsync(
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser.Id,
            "execution-read-a");
        using var client = CreateClient(
            _authorization.OrganizationAUser,
            _authorization.OrganizationAId);

        var response = await client.GetAsync(ExecutionPath(execution.Id));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(execution.Id, body.GetProperty("id").GetGuid());
        Assert.Equal(_authorization.OrganizationAId, body.GetProperty("orgId").GetInt32());
        Assert.Equal(workflow.Id, body.GetProperty("workflow").GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task GetExecution_WithForeignExecutionInAuthorizedSelection_DeniesWithoutDisclosureOrSideEffects()
    {
        var (execution, workflow) = await CreateExecutionAsync(
            _authorization.OrganizationBId,
            _authorization.OrganizationBUser.Id,
            "execution-read-b");
        using var client = CreateClient(
            _authorization.BothOrganizationsUser,
            _authorization.OrganizationAId);
        var countsBefore = await GetExecutionCountsAsync();

        var response = await client.GetAsync(ExecutionPath(execution.Id));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain(workflow.Id.ToString(), body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(_authorization.OrganizationBUser.Email, body, StringComparison.OrdinalIgnoreCase);
        await AssertNoExecutionSideEffectsAsync(countsBefore);
    }

    [Fact]
    public async Task GetExecution_WithoutSelectedOrganizationClaim_DeniesWithoutDisclosureOrSideEffects()
    {
        var (execution, workflow) = await CreateExecutionAsync(
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser.Id,
            "execution-read-a");
        using var client = CreateClient(
            _authorization.OrganizationBUser,
            _authorization.OrganizationAId);
        var countsBefore = await GetExecutionCountsAsync();

        var response = await client.GetAsync(ExecutionPath(execution.Id));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain(workflow.Id.ToString(), body, StringComparison.OrdinalIgnoreCase);
        await AssertNoExecutionSideEffectsAsync(countsBefore);
    }

    [Fact]
    public async Task GetExecution_WithMissingExecution_DeniesWithoutSideEffects()
    {
        using var client = CreateClient(
            _authorization.OrganizationAUser,
            _authorization.OrganizationAId);
        var countsBefore = await GetExecutionCountsAsync();

        var response = await client.GetAsync(ExecutionPath(Guid.NewGuid()));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await AssertNoExecutionSideEffectsAsync(countsBefore);
    }

    [Fact]
    public async Task GetExecution_Unauthenticated_DeniesWithoutDisclosureOrSideEffects()
    {
        var (execution, workflow) = await CreateExecutionAsync(
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser.Id,
            "execution-read-a");
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("x-sw-org-id", _authorization.OrganizationAId.ToString());
        var countsBefore = await GetExecutionCountsAsync();

        var response = await client.GetAsync(ExecutionPath(execution.Id));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain(workflow.Id.ToString(), body, StringComparison.OrdinalIgnoreCase);
        await AssertNoExecutionSideEffectsAsync(countsBefore);
    }

    private HttpClient CreateClient(AuthorizationTestUser user, int selectedOrganizationId)
    {
        var client = _authorization.CreateClient(_factory, user);
        client.DefaultRequestHeaders.Add("x-sw-org-id", selectedOrganizationId.ToString());
        return client;
    }

    private async Task<(Run Execution, Workflow Workflow)> CreateExecutionAsync(
        int organizationId,
        Guid authorId,
        string name)
    {
        var workflow = await AuthorizationTestWorkflows.CreateAsync(
            _factory,
            organizationId,
            authorId,
            name);

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var revision = await db.WorkflowRevisions.SingleAsync(candidate => candidate.WorkflowId == workflow.Id);
        var execution = new Run(revision) {AuthorId = authorId};
        db.Runs.Add(execution);
        await db.SaveChangesAsync();
        return (execution, workflow);
    }

    private async Task<(int Runs, int Jobs, int Data)> GetExecutionCountsAsync()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        return (
            await db.Runs.CountAsync(),
            await db.Jobs.CountAsync(),
            await db.RunData.CountAsync());
    }

    private async Task AssertNoExecutionSideEffectsAsync((int Runs, int Jobs, int Data) countsBefore)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        Assert.Equal(countsBefore.Runs, await db.Runs.CountAsync());
        Assert.Equal(countsBefore.Jobs, await db.Jobs.CountAsync());
        Assert.Equal(countsBefore.Data, await db.RunData.CountAsync());
    }

    private static string ExecutionPath(Guid executionId) => $"/api/v1/executions/{executionId}";
}
