using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StepWise.Data.Models;
using StepWise.Orchestration;

namespace StepWise.Server.Tests;

[Collection(ServerIntegrationCollection.Name)]
public class ExecutionCreateAuthorizationTests(ServerIntegrationFixture fixture)
{
    private readonly CustomWebApplicationFactory<Program> _factory = fixture.Factory;
    private readonly AuthorizationTestContext _authorization = fixture.Authorization;

    [Fact]
    public async Task CreateExecution_WithMatchingRouteAndWorkflow_CreatesRunAndJob()
    {
        var workflow = await CreateTaskWorkflowAsync(
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser.Id,
            "workflow-a");
        using var client = _authorization.CreateClient(_factory, _authorization.OrganizationAUser);
        var countsBefore = await GetExecutionCountsAsync();

        var response = await client.PostAsync(
            ExecutionPath(_authorization.OrganizationAId, workflow.Id),
            null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var execution = await response.Content.ReadFromJsonAsync<JsonElement>();
        var executionId = execution.GetProperty("id").GetGuid();
        Assert.Equal(_authorization.OrganizationAId, execution.GetProperty("orgId").GetInt32());
        Assert.Equal(workflow.Id, execution.GetProperty("workflow").GetProperty("id").GetGuid());

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        Assert.Equal(countsBefore.Runs + 1, await db.Runs.CountAsync());
        Assert.Equal(countsBefore.Jobs + 1, await db.Jobs.CountAsync());
        var run = await db.Runs.Include(candidate => candidate.Steps).SingleAsync(candidate => candidate.Id == executionId);
        var step = Assert.Single(run.Steps);
        Assert.True(await db.Jobs.AnyAsync(job =>
            job.OrgId == _authorization.OrganizationAId && job.Key == step.Id.ToString()));
    }

    [Fact]
    public async Task CreateExecution_WithForeignWorkflowInAuthorizedRoute_DeniesWithoutRunOrJob()
    {
        var workflow = await CreateTaskWorkflowAsync(
            _authorization.OrganizationBId,
            _authorization.OrganizationBUser.Id,
            "workflow-b");
        using var client = _authorization.CreateClient(_factory, _authorization.BothOrganizationsUser);
        var countsBefore = await GetExecutionCountsAsync();

        var response = await client.PostAsync(
            ExecutionPath(_authorization.OrganizationAId, workflow.Id),
            null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await AssertNoExecutionSideEffectsAsync(countsBefore);
    }

    [Fact]
    public async Task CreateExecution_WithoutRouteOrganizationClaim_DeniesWithoutRunOrJob()
    {
        var workflow = await CreateTaskWorkflowAsync(
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser.Id,
            "workflow-a");
        using var client = _authorization.CreateClient(_factory, _authorization.OrganizationBUser);
        var countsBefore = await GetExecutionCountsAsync();

        var response = await client.PostAsync(
            ExecutionPath(_authorization.OrganizationAId, workflow.Id),
            null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        await AssertNoExecutionSideEffectsAsync(countsBefore);
    }

    [Fact]
    public async Task CreateExecution_WithMissingWorkflow_DeniesWithoutRunOrJob()
    {
        using var client = _authorization.CreateClient(_factory, _authorization.OrganizationAUser);
        var countsBefore = await GetExecutionCountsAsync();

        var response = await client.PostAsync(
            ExecutionPath(_authorization.OrganizationAId, Guid.NewGuid()),
            null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await AssertNoExecutionSideEffectsAsync(countsBefore);
    }

    [Fact]
    public async Task CreateExecution_Unauthenticated_DeniesWithoutRunOrJob()
    {
        var workflow = await CreateTaskWorkflowAsync(
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser.Id,
            "workflow-a");
        using var client = _factory.CreateClient();
        var countsBefore = await GetExecutionCountsAsync();

        var response = await client.PostAsync(
            ExecutionPath(_authorization.OrganizationAId, workflow.Id),
            null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        await AssertNoExecutionSideEffectsAsync(countsBefore);
    }

    private Task<Workflow> CreateTaskWorkflowAsync(int organizationId, Guid authorId, string name) =>
        AuthorizationTestWorkflows.CreateAsync(
            _factory,
            organizationId,
            authorId,
            name,
            AuthorizationTestWorkflows.TaskSpec());

    private async Task<(int Runs, int Jobs)> GetExecutionCountsAsync()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        return (await db.Runs.CountAsync(), await db.Jobs.CountAsync());
    }

    private async Task AssertNoExecutionSideEffectsAsync((int Runs, int Jobs) countsBefore)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        Assert.Equal(countsBefore.Runs, await db.Runs.CountAsync());
        Assert.Equal(countsBefore.Jobs, await db.Jobs.CountAsync());
    }

    private static string ExecutionPath(int organizationId, Guid workflowId) =>
        $"/api/v1/orgs/{organizationId}/workflows/{workflowId}/executions";
}
