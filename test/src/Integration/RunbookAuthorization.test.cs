using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.Orchestration;

namespace StepWise.Server.Test;

[Collection(ServerIntegrationCollection.Name)]
public class RunbookAuthorizationTests(ServerIntegrationFixture fixture)
{
    private readonly CustomWebApplicationFactory<Program> _factory = fixture.Factory;
    private readonly AuthorizationTestContext _authorization = fixture.Authorization;

    [Fact]
    public async Task RunbookOperations_WithMatchingRoute_SucceedWithinOrganization()
    {
        var parent = await CreateRunbookAsync(
            _authorization.OrganizationAId,
            "runbook-parent-a");
        var runbook = await AuthorizationTestRunbooks.CreateAsync(
            _factory,
            _authorization,
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser,
            "runbook-child-a",
            parent.WorkspaceId,
            parent.Id);
        var target = await CreateRunbookAsync(
            _authorization.OrganizationAId,
            "runbook-target-a");
        using var client = _authorization.CreateClient(_factory, _authorization.OrganizationAUser);

        var get = await client.GetAsync(RunbookPath(_authorization.OrganizationAId, runbook.Id));
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);

        var update = await client.PutAsJsonAsync(
            RunbookPath(_authorization.OrganizationAId, runbook.Id),
            new RunbookUpdateDto {Name = "runbook-updated-a"});
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        var path = await client.GetAsync(
            $"{RunbookPath(_authorization.OrganizationAId, runbook.Id)}/path");
        Assert.Equal(HttpStatusCode.OK, path.StatusCode);
        var ancestors = await path.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains(ancestors.EnumerateArray(), item => item.GetProperty("id").GetGuid() == parent.Id);
        Assert.Contains(ancestors.EnumerateArray(), item => item.GetProperty("id").GetGuid() == runbook.Id);

        var move = await client.PostAsJsonAsync(
            $"{RunbookPath(_authorization.OrganizationAId, runbook.Id)}/move",
            new RunbookMoveDto {TargetId = target.Id, Operation = RunbookMoveOp.InsertInto});
        Assert.Equal(HttpStatusCode.OK, move.StatusCode);
        var moved = await move.Content.ReadFromJsonAsync<RunbookDto>();
        Assert.Equal(target.Id, moved?.ParentId);

        var publish = await client.PostAsync(
            $"{RunbookPath(_authorization.OrganizationAId, runbook.Id)}/publish",
            null);
        Assert.Equal(HttpStatusCode.OK, publish.StatusCode);

        await SetLatestWorkflowDefinitionAsync(runbook.WorkflowRef.Id, AuthorizationTestWorkflows.TaskSpec());
        var execute = await client.PostAsync(
            $"{RunbookPath(_authorization.OrganizationAId, runbook.Id)}/execute",
            null);
        Assert.True(
            execute.IsSuccessStatusCode,
            $"Expected successful execution, received {execute.StatusCode}: {await execute.Content.ReadAsStringAsync()}");
        var runbookExecution = await execute.Content.ReadFromJsonAsync<JsonElement>();
        var runbookExecutionId = runbookExecution.GetProperty("id").GetGuid();

        var getExecution = await client.GetAsync(
            RunbookExecutionPath(_authorization.OrganizationAId, runbookExecutionId));
        Assert.Equal(HttpStatusCode.OK, getExecution.StatusCode);

        var listExecutions = await client.GetAsync(
            $"{RunbookPath(_authorization.OrganizationAId, runbook.Id)}/executions");
        Assert.Equal(HttpStatusCode.OK, listExecutions.StatusCode);
        var executions = await listExecutions.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains(executions.EnumerateArray(), item =>
            item.GetProperty("id").GetGuid() == runbookExecutionId);

        var disposable = await CreateRunbookAsync(
            _authorization.OrganizationAId,
            "runbook-delete-a");
        var delete = await client.DeleteAsync(
            RunbookPath(_authorization.OrganizationAId, disposable.Id));
        Assert.Equal(HttpStatusCode.OK, delete.StatusCode);
        Assert.False(await RunbookExistsAsync(disposable.Id));
    }

    [Fact]
    public async Task CreateRunbook_WithForeignExplicitWorkspace_DeniesWithoutSideEffects()
    {
        var foreignWorkspaceId = await AuthorizationTestRunbooks.GetDefaultWorkspaceIdAsync(
            _factory,
            _authorization.OrganizationBId);
        using var client = _authorization.CreateClient(_factory, _authorization.BothOrganizationsUser);
        var before = await GetCreationCountsAsync();

        var response = await client.PostAsJsonAsync(
            $"/api/v1/orgs/{_authorization.OrganizationAId}/{foreignWorkspaceId}/runbooks",
            new RunbookCreateDto {Name = "foreign-workspace"});

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(before, await GetCreationCountsAsync());
    }

    [Fact]
    public async Task CreateRunbook_WithForeignParent_DeniesWithoutSideEffects()
    {
        var foreignParent = await CreateRunbookAsync(
            _authorization.OrganizationBId,
            "runbook-parent-b",
            _authorization.BothOrganizationsUser);
        var workspaceId = await AuthorizationTestRunbooks.GetDefaultWorkspaceIdAsync(
            _factory,
            _authorization.OrganizationAId);
        using var client = _authorization.CreateClient(_factory, _authorization.BothOrganizationsUser);
        var before = await GetCreationCountsAsync();

        var response = await client.PostAsJsonAsync(
            $"/api/v1/orgs/{_authorization.OrganizationAId}/{workspaceId}/runbooks",
            new RunbookCreateDto {Name = "foreign-parent", ParentId = foreignParent.Id});

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(before, await GetCreationCountsAsync());
    }

    [Fact]
    public async Task RunbookMutations_WithForeignRunbookInAuthorizedRoute_DenyWithoutSideEffects()
    {
        var foreign = await CreateRunbookAsync(
            _authorization.OrganizationBId,
            "foreign-runbook-b",
            _authorization.BothOrganizationsUser);
        var target = await CreateRunbookAsync(
            _authorization.OrganizationAId,
            "move-target-a",
            _authorization.BothOrganizationsUser);
        using var client = _authorization.CreateClient(_factory, _authorization.BothOrganizationsUser);
        var before = await GetRunbookStateAsync(foreign.Id);

        var get = await client.GetAsync(RunbookPath(_authorization.OrganizationAId, foreign.Id));
        var update = await client.PutAsJsonAsync(
            RunbookPath(_authorization.OrganizationAId, foreign.Id),
            new RunbookUpdateDto {Name = "unauthorized-name"});
        var path = await client.GetAsync(
            $"{RunbookPath(_authorization.OrganizationAId, foreign.Id)}/path");
        var move = await client.PostAsJsonAsync(
            $"{RunbookPath(_authorization.OrganizationAId, foreign.Id)}/move",
            new RunbookMoveDto {TargetId = target.Id, Operation = RunbookMoveOp.InsertInto});
        var publish = await client.PostAsync(
            $"{RunbookPath(_authorization.OrganizationAId, foreign.Id)}/publish",
            null);
        var execute = await client.PostAsync(
            $"{RunbookPath(_authorization.OrganizationAId, foreign.Id)}/execute",
            null);
        var delete = await client.DeleteAsync(RunbookPath(_authorization.OrganizationAId, foreign.Id));

        Assert.All(new[] {get, update, path, move, publish, execute, delete}, response =>
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode));
        Assert.Equal(before, await GetRunbookStateAsync(foreign.Id));
    }

    [Fact]
    public async Task RunbookExecutionReads_WithForeignRoute_DenyWithoutContent()
    {
        var runbook = await CreateRunbookAsync(
            _authorization.OrganizationBId,
            "runbook-execution-b",
            _authorization.BothOrganizationsUser);
        await SetLatestWorkflowDefinitionAsync(runbook.WorkflowRef.Id, AuthorizationTestWorkflows.TaskSpec());
        using var organizationBClient = _authorization.CreateClient(
            _factory,
            _authorization.BothOrganizationsUser);
        var execute = await organizationBClient.PostAsync(
            $"{RunbookPath(_authorization.OrganizationBId, runbook.Id)}/execute",
            null);
        Assert.True(
            execute.IsSuccessStatusCode,
            $"Expected successful execution, received {execute.StatusCode}: {await execute.Content.ReadAsStringAsync()}");
        var execution = await execute.Content.ReadFromJsonAsync<JsonElement>();
        var runbookExecutionId = execution.GetProperty("id").GetGuid();

        var get = await organizationBClient.GetAsync(
            RunbookExecutionPath(_authorization.OrganizationAId, runbookExecutionId));
        var list = await organizationBClient.GetAsync(
            $"{RunbookPath(_authorization.OrganizationAId, runbook.Id)}/executions");

        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, list.StatusCode);
        Assert.DoesNotContain(runbookExecutionId.ToString(), await get.Content.ReadAsStringAsync());
        Assert.DoesNotContain(runbookExecutionId.ToString(), await list.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task GetPath_WithForeignMalformedAncestor_DoesNotTraverseOutsideOrganization()
    {
        var child = await CreateRunbookAsync(
            _authorization.OrganizationAId,
            "malformed-child-a",
            _authorization.BothOrganizationsUser);
        var foreignParent = await CreateRunbookAsync(
            _authorization.OrganizationBId,
            "malformed-parent-b",
            _authorization.BothOrganizationsUser);
        await SetParentAsync(child.Id, foreignParent.Id);
        using var client = _authorization.CreateClient(_factory, _authorization.BothOrganizationsUser);

        var response = await client.GetAsync(
            $"{RunbookPath(_authorization.OrganizationAId, child.Id)}/path");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var path = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains(path.EnumerateArray(), item => item.GetProperty("id").GetGuid() == child.Id);
        Assert.DoesNotContain(path.EnumerateArray(), item => item.GetProperty("id").GetGuid() == foreignParent.Id);
    }

    [Fact]
    public async Task GetRunbook_WithoutRouteOrganizationClaim_DeniesWithoutContent()
    {
        var runbook = await CreateRunbookAsync(
            _authorization.OrganizationAId,
            "runbook-a");
        using var client = _authorization.CreateClient(_factory, _authorization.OrganizationBUser);

        var response = await client.GetAsync(RunbookPath(_authorization.OrganizationAId, runbook.Id));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.DoesNotContain(runbook.Id.ToString(), await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task GetRunbook_Unauthenticated_DeniesWithoutContent()
    {
        var runbook = await CreateRunbookAsync(
            _authorization.OrganizationAId,
            "runbook-a");
        using var client = _factory.CreateClient();

        var response = await client.GetAsync(RunbookPath(_authorization.OrganizationAId, runbook.Id));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private Task<RunbookDto> CreateRunbookAsync(
        int organizationId,
        string name,
        AuthorizationTestUser? user = null) =>
        AuthorizationTestRunbooks.CreateAsync(
            _factory,
            _authorization,
            organizationId,
            user ?? _authorization.OrganizationAUser,
            name);

    private async Task SetLatestWorkflowDefinitionAsync(Guid workflowId, WorkflowSpec definition)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var revision = await db.WorkflowRevisions
            .Where(candidate => candidate.WorkflowId == workflowId)
            .OrderByDescending(candidate => candidate.Revision)
            .FirstAsync();
        revision.Definition = definition;
        await db.SaveChangesAsync();
    }

    private async Task SetParentAsync(Guid runbookId, Guid parentId)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        await db.Runbooks
            .Where(runbook => runbook.Id == runbookId)
            .ExecuteUpdateAsync(update => update.SetProperty(runbook => runbook.ParentId, parentId));
    }

    private async Task<bool> RunbookExistsAsync(Guid runbookId)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        return await db.Runbooks.AnyAsync(runbook => runbook.Id == runbookId);
    }

    private async Task<CreationCounts> GetCreationCountsAsync()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        return new(
            await db.Runbooks.CountAsync(),
            await db.Docs.CountAsync(),
            await db.Workflows.CountAsync());
    }

    private async Task<RunbookState> GetRunbookStateAsync(Guid runbookId)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var runbook = await db.Runbooks.SingleAsync(candidate => candidate.Id == runbookId);
        return new(
            runbook.Name,
            runbook.ParentId,
            await db.WorkflowRevisions.CountAsync(revision => revision.WorkflowId == runbook.WorkflowId),
            await db.RunbookPublications.CountAsync(publication => publication.Runbook.Id == runbookId),
            await db.RunbookRuns.CountAsync(run => run.RunbookId == runbookId),
            await db.Runs.CountAsync(run => run.Workflow.WorkflowId == runbook.WorkflowId));
    }

    private static string RunbookPath(int organizationId, Guid runbookId) =>
        $"/api/v1/orgs/{organizationId}/runbooks/{runbookId}";

    private static string RunbookExecutionPath(int organizationId, Guid executionId) =>
        $"/api/v1/orgs/{organizationId}/runbook-executions/{executionId}";

    private sealed record CreationCounts(int Runbooks, int Docs, int Workflows);

    private sealed record RunbookState(
        string Name,
        Guid? ParentId,
        int Revisions,
        int Publications,
        int RunbookRuns,
        int Runs);
}
