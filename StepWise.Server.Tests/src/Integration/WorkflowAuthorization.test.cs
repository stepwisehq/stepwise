using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StepWise.Data.Models;
using StepWise.Orchestration;
using StepWise.Orchestration.Dto;

namespace StepWise.Server.Tests;

[Collection(ServerIntegrationCollection.Name)]
public class WorkflowAuthorizationTests(ServerIntegrationFixture fixture)
{
    private readonly CustomWebApplicationFactory<Program> _factory = fixture.Factory;
    private readonly AuthorizationTestContext _authorization = fixture.Authorization;

    [Fact]
    public async Task GetWorkflow_WithMatchingRouteAndClaim_ReturnsLatestAndRequestedRevision()
    {
        var workflow = await AuthorizationTestWorkflows.CreateAsync(
            _factory,
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser.Id,
            "workflow-a");
        using var client = _authorization.CreateClient(_factory, _authorization.OrganizationAUser);

        var latestResponse = await client.GetAsync(WorkflowPath(_authorization.OrganizationAId, workflow.Id));
        var revisionResponse = await client.GetAsync($"{WorkflowPath(_authorization.OrganizationAId, workflow.Id)}?revision=0");

        Assert.Equal(HttpStatusCode.OK, latestResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, revisionResponse.StatusCode);
        var latest = Assert.IsType<WorkflowDto>(await latestResponse.Content.ReadFromJsonAsync<WorkflowDto>());
        var revision = Assert.IsType<WorkflowDto>(await revisionResponse.Content.ReadFromJsonAsync<WorkflowDto>());
        Assert.Equivalent(new {
            OrgId = _authorization.OrganizationAId,
            Name = "workflow-a",
            Ref = new {Id = workflow.Id, Revision = 0},
        }, latest);
        Assert.Equivalent(latest, revision, strict: true);
    }

    [Fact]
    public async Task GetWorkflow_WithoutRouteOrganizationClaim_ReturnsForbiddenWithoutWorkflow()
    {
        var workflow = await AuthorizationTestWorkflows.CreateAsync(
            _factory,
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser.Id,
            "protected-a");
        using var client = _authorization.CreateClient(_factory, _authorization.OrganizationBUser);

        var response = await client.GetAsync(WorkflowPath(_authorization.OrganizationAId, workflow.Id));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.DoesNotContain("protected-a", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task GetWorkflow_WithForeignWorkflowInAuthorizedRoute_ReturnsNotFoundWithoutWorkflow()
    {
        var workflow = await AuthorizationTestWorkflows.CreateAsync(
            _factory,
            _authorization.OrganizationBId,
            _authorization.OrganizationBUser.Id,
            "protected-b");
        using var client = _authorization.CreateClient(_factory, _authorization.BothOrganizationsUser);

        var response = await client.GetAsync(WorkflowPath(_authorization.OrganizationAId, workflow.Id));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.DoesNotContain("protected-b", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task GetWorkflow_Unauthenticated_ReturnsUnauthorizedWithoutWorkflow()
    {
        var workflow = await AuthorizationTestWorkflows.CreateAsync(
            _factory,
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser.Id,
            "unauthenticated-a");
        using var client = _factory.CreateClient();

        var response = await client.GetAsync(WorkflowPath(_authorization.OrganizationAId, workflow.Id));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.DoesNotContain("unauthenticated-a", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task UpdateWorkflow_WithMatchingRouteAndClaim_CreatesRevisionInWorkflowOrganization()
    {
        var workflow = await AuthorizationTestWorkflows.CreateAsync(
            _factory,
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser.Id,
            "workflow-a");
        using var client = _authorization.CreateClient(_factory, _authorization.OrganizationAUser);
        var update = CreateWorkflowDto("workflow-a-updated");

        var response = await client.PutAsJsonAsync(
            WorkflowPath(_authorization.OrganizationAId, workflow.Id),
            update);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var revision = Assert.IsType<WorkflowDto>(await response.Content.ReadFromJsonAsync<WorkflowDto>());
        Assert.Equivalent(new {
            OrgId = _authorization.OrganizationAId,
            Name = "workflow-a-updated",
            Ref = new {Id = workflow.Id, Revision = 1},
        }, revision);

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var storedRevision = await db.WorkflowRevisions.SingleAsync(candidate =>
            candidate.WorkflowId == workflow.Id && candidate.Revision == 1);
        Assert.Equal(_authorization.OrganizationAId, storedRevision.OrgId);
    }

    [Fact]
    public async Task UpdateWorkflow_WithoutRouteOrganizationClaim_DeniesWithoutRevision()
    {
        var workflow = await AuthorizationTestWorkflows.CreateAsync(
            _factory,
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser.Id,
            "workflow-a");
        using var client = _authorization.CreateClient(_factory, _authorization.OrganizationBUser);

        var response = await client.PutAsJsonAsync(
            WorkflowPath(_authorization.OrganizationAId, workflow.Id),
            CreateWorkflowDto("denied-a"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        await AssertOnlyInitialRevisionAsync(workflow.Id);
    }

    [Fact]
    public async Task UpdateWorkflow_WithForeignWorkflowInAuthorizedRoute_DeniesWithoutRevision()
    {
        var workflow = await AuthorizationTestWorkflows.CreateAsync(
            _factory,
            _authorization.OrganizationBId,
            _authorization.OrganizationBUser.Id,
            "workflow-b");
        using var client = _authorization.CreateClient(_factory, _authorization.BothOrganizationsUser);

        var response = await client.PutAsJsonAsync(
            WorkflowPath(_authorization.OrganizationAId, workflow.Id),
            CreateWorkflowDto("cross-organization"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await AssertOnlyInitialRevisionAsync(workflow.Id);
    }

    [Fact]
    public async Task UpdateWorkflow_Unauthenticated_DeniesWithoutRevision()
    {
        var workflow = await AuthorizationTestWorkflows.CreateAsync(
            _factory,
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser.Id,
            "workflow-a");
        using var client = _factory.CreateClient();

        var response = await client.PutAsJsonAsync(
            WorkflowPath(_authorization.OrganizationAId, workflow.Id),
            CreateWorkflowDto("unauthenticated"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        await AssertOnlyInitialRevisionAsync(workflow.Id);
    }

    private async Task AssertOnlyInitialRevisionAsync(Guid workflowId)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var revisions = await db.WorkflowRevisions
            .Where(revision => revision.WorkflowId == workflowId)
            .Select(revision => revision.Revision)
            .ToListAsync();
        Assert.Equal([0], revisions);
    }

    private static WorkflowCreateDto CreateWorkflowDto(string name) => new() {
        Name = name,
        Definition = AuthorizationTestWorkflows.CompletedSpec().ToJson(),
    };

    private static string WorkflowPath(int organizationId, Guid workflowId) =>
        $"/api/v1/orgs/{organizationId}/workflows/{workflowId}";
}
