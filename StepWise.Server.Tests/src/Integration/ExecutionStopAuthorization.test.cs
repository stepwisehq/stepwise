using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StepWise.Data.Models;
using StepWise.Orchestration;

namespace StepWise.Server.Tests;

[Collection(ServerIntegrationCollection.Name)]
public class ExecutionStopAuthorizationTests(ServerIntegrationFixture fixture)
{
    private readonly CustomWebApplicationFactory<Program> _factory = fixture.Factory;
    private readonly AuthorizationTestContext _authorization = fixture.Authorization;

    [Fact]
    public async Task StopExecution_WithMatchingRouteAndExecution_StopsRunAndDeletesJob()
    {
        var executionId = await CreateTaskExecutionAsync(
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser,
            "execution-stop-a");
        using var client = _authorization.CreateClient(_factory, _authorization.OrganizationAUser);
        var before = await GetExecutionStateAsync(executionId);
        Assert.Equal(RunStatus.Running, before.RunStatus);
        Assert.Equal(StepStatus.Running, before.StepStatus);
        Assert.True(before.JobExists);

        var response = await client.PostAsync(
            StopPath(_authorization.OrganizationAId, executionId),
            null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(await response.Content.ReadFromJsonAsync<bool>());
        var after = await GetExecutionStateAsync(executionId);
        Assert.Equal(RunStatus.Failed, after.RunStatus);
        Assert.Equal(StepStatus.Failed, after.StepStatus);
        Assert.False(after.JobExists);
        Assert.Equal(before.RunCount, after.RunCount);
        Assert.Equal(before.JobCount - 1, after.JobCount);
    }

    [Fact]
    public async Task StopExecution_WithForeignExecutionInAuthorizedRoute_DeniesWithoutSideEffects()
    {
        var executionId = await CreateTaskExecutionAsync(
            _authorization.OrganizationBId,
            _authorization.OrganizationBUser,
            "execution-stop-b");
        using var client = _authorization.CreateClient(_factory, _authorization.BothOrganizationsUser);
        var before = await GetExecutionStateAsync(executionId);

        var response = await client.PostAsync(
            StopPath(_authorization.OrganizationAId, executionId),
            null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(before, await GetExecutionStateAsync(executionId));
    }

    [Fact]
    public async Task StopExecution_WithoutRouteOrganizationClaim_DeniesWithoutSideEffects()
    {
        var executionId = await CreateTaskExecutionAsync(
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser,
            "execution-stop-a");
        using var client = _authorization.CreateClient(_factory, _authorization.OrganizationBUser);
        var before = await GetExecutionStateAsync(executionId);

        var response = await client.PostAsync(
            StopPath(_authorization.OrganizationAId, executionId),
            null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(before, await GetExecutionStateAsync(executionId));
    }

    [Fact]
    public async Task StopExecution_WithMissingExecution_DeniesWithoutSideEffects()
    {
        using var client = _authorization.CreateClient(_factory, _authorization.OrganizationAUser);
        var before = await GetCountsAsync();

        var response = await client.PostAsync(
            StopPath(_authorization.OrganizationAId, Guid.NewGuid()),
            null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(before, await GetCountsAsync());
    }

    [Fact]
    public async Task StopExecution_Unauthenticated_DeniesWithoutSideEffects()
    {
        var executionId = await CreateTaskExecutionAsync(
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser,
            "execution-stop-a");
        using var client = _factory.CreateClient();
        var before = await GetExecutionStateAsync(executionId);

        var response = await client.PostAsync(
            StopPath(_authorization.OrganizationAId, executionId),
            null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(before, await GetExecutionStateAsync(executionId));
    }

    private async Task<Guid> CreateTaskExecutionAsync(
        int organizationId,
        AuthorizationTestUser user,
        string name) =>
        await AuthorizationTestExecutions.CreateAsync(
            _factory,
            _authorization,
            organizationId,
            user,
            name,
            AuthorizationTestWorkflows.TaskSpec());

    private async Task<ExecutionState> GetExecutionStateAsync(Guid executionId)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var execution = await db.Runs
            .Include(candidate => candidate.Steps)
            .SingleAsync(candidate => candidate.Id == executionId);
        var step = Assert.Single(execution.Steps);
        return new(
            execution.Status,
            step.Status,
            await db.Jobs.AnyAsync(job => job.Key == step.Id.ToString()),
            await db.Runs.CountAsync(),
            await db.Jobs.CountAsync());
    }

    private async Task<(int Runs, int Jobs)> GetCountsAsync()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        return (await db.Runs.CountAsync(), await db.Jobs.CountAsync());
    }

    private static string StopPath(int organizationId, Guid executionId) =>
        $"/api/v1/orgs/{organizationId}/executions/{executionId}/stop";

    private sealed record ExecutionState(
        RunStatus RunStatus,
        StepStatus StepStatus,
        bool JobExists,
        int RunCount,
        int JobCount);
}
