using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.Orchestration;

namespace StepWise.Server.Tests;

[Collection(ServerIntegrationCollection.Name)]
public class PersonalListAuthorizationTests(ServerIntegrationFixture fixture)
{
    private readonly CustomWebApplicationFactory<Program> _factory = fixture.Factory;
    private readonly AuthorizationTestContext _authorization = fixture.Authorization;

    [Fact]
    public async Task GetExecutionsForUser_ReturnsOnlySelectedOrganization()
    {
        var executionA = await CreateExecutionAsync(
            _authorization.OrganizationAId,
            _authorization.BothOrganizationsUser,
            "personal-execution-a",
            AuthorizationTestWorkflows.TaskSpec());
        var executionB = await CreateExecutionAsync(
            _authorization.OrganizationBId,
            _authorization.BothOrganizationsUser,
            "personal-execution-b",
            AuthorizationTestWorkflows.TaskSpec());
        using var client = CreateSelectedClient(
            _authorization.BothOrganizationsUser,
            _authorization.OrganizationAId);

        var response = await client.GetAsync("/api/v1/executions/user");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var executions = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains(executions.EnumerateArray(), item =>
            item.GetProperty("id").GetGuid() == executionA &&
            item.GetProperty("orgId").GetInt32() == _authorization.OrganizationAId);
        Assert.DoesNotContain(executions.EnumerateArray(), item =>
            item.GetProperty("id").GetGuid() == executionB);
        Assert.All(executions.EnumerateArray(), item =>
            Assert.Equal(_authorization.OrganizationAId, item.GetProperty("orgId").GetInt32()));
    }

    [Fact]
    public async Task GetExecutionsForUser_WithoutSelectedOrganizationClaim_DeniesWithoutContent()
    {
        var executionId = await CreateExecutionAsync(
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser,
            "personal-execution-a",
            AuthorizationTestWorkflows.TaskSpec());
        using var client = CreateSelectedClient(
            _authorization.OrganizationBUser,
            _authorization.OrganizationAId);

        var response = await client.GetAsync("/api/v1/executions/user");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.DoesNotContain(executionId.ToString(), await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task GetExecutionsForUser_Unauthenticated_DeniesWithoutContent()
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("x-sw-org-id", _authorization.OrganizationAId.ToString());

        var response = await client.GetAsync("/api/v1/executions/user");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetStepActivityForUser_ReturnsOnlySelectedOrganization()
    {
        var activityA = await CreateReviewActivityAsync(
            _authorization.OrganizationAId,
            "personal-activity-a");
        var activityB = await CreateReviewActivityAsync(
            _authorization.OrganizationBId,
            "personal-activity-b");
        using var client = CreateSelectedClient(
            _authorization.BothOrganizationsUser,
            _authorization.OrganizationAId);

        var response = await client.GetAsync("/api/v1/steps/user");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var activity = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains(activity.EnumerateArray(), item =>
            item.GetProperty("runbookExecutionId").GetGuid() == activityA.RunbookExecutionId &&
            item.GetProperty("orgId").GetInt32() == _authorization.OrganizationAId);
        Assert.DoesNotContain(activity.EnumerateArray(), item =>
            item.GetProperty("runbookExecutionId").GetGuid() == activityB.RunbookExecutionId);
        Assert.All(activity.EnumerateArray(), item =>
            Assert.Equal(_authorization.OrganizationAId, item.GetProperty("orgId").GetInt32()));
    }

    [Fact]
    public async Task GetStepActivityForUser_WithoutSelectedOrganizationClaim_DeniesWithoutContent()
    {
        var activity = await CreateReviewActivityAsync(
            _authorization.OrganizationAId,
            "personal-activity-a");
        using var client = CreateSelectedClient(
            _authorization.OrganizationBUser,
            _authorization.OrganizationAId);

        var response = await client.GetAsync("/api/v1/steps/user");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.DoesNotContain(
            activity.RunbookExecutionId.ToString(),
            await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task GetStepActivityForUser_Unauthenticated_DeniesWithoutContent()
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("x-sw-org-id", _authorization.OrganizationAId.ToString());

        var response = await client.GetAsync("/api/v1/steps/user");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private HttpClient CreateSelectedClient(AuthorizationTestUser user, int selectedOrganizationId)
    {
        var client = _authorization.CreateClient(_factory, user);
        client.DefaultRequestHeaders.Add("x-sw-org-id", selectedOrganizationId.ToString());
        return client;
    }

    private Task<Guid> CreateExecutionAsync(
        int organizationId,
        AuthorizationTestUser user,
        string name,
        WorkflowSpec definition) =>
        AuthorizationTestExecutions.CreateAsync(
            _factory,
            _authorization,
            organizationId,
            user,
            name,
            definition);

    private async Task<ReviewActivity> CreateReviewActivityAsync(int organizationId, string name)
    {
        var executionId = await CreateExecutionAsync(
            organizationId,
            _authorization.BothOrganizationsUser,
            name,
            AuthorizationTestWorkflows.ReviewSpec(_authorization.BothOrganizationsUser.Email));
        var page = await CreatePageAsync(organizationId, name);

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var execution = await db.Runs
            .Include(run => run.Workflow)
            .SingleAsync(run => run.Id == executionId);
        var dbPage = await db.Pages.SingleAsync(candidate => candidate.Id == page.Id);
        var snapshot = await db.DocSnapshots
            .Where(candidate => candidate.DocId == dbPage.DocId && candidate.IsPublished)
            .OrderByDescending(candidate => candidate.Version)
            .FirstAsync();
        var publication = new PagePublication {
            OrgId = organizationId,
            PageId = dbPage.Id,
            Page = dbPage,
            DocId = snapshot.DocId,
            DocVersion = snapshot.Version,
            DocSnapshot = snapshot,
            WorkflowId = execution.Workflow.WorkflowId,
            WorkflowRevision = execution.Workflow.Revision,
            Workflow = execution.Workflow,
            PublishedById = _authorization.BothOrganizationsUser.Id,
        };
        db.PagePublications.Add(publication);
        await db.SaveChangesAsync();
        dbPage.CurrentPublicationId = publication.Id;
        dbPage.CurrentPublication = publication;
        var runbookExecution = new RunbookExecution {
            Id = Guid.NewGuid(),
            OrgId = organizationId,
            PageId = dbPage.Id,
            Page = dbPage,
            PublicationId = publication.Id,
            Publication = publication,
            RunId = execution.Id,
            Run = execution,
        };
        db.RunbookExecutions.Add(runbookExecution);
        await db.SaveChangesAsync();
        return new(runbookExecution.Id);
    }

    private async Task<PageDto> CreatePageAsync(int organizationId, string name)
        => await AuthorizationTestPages.CreateAsync(
            _factory,
            _authorization,
            organizationId,
            _authorization.BothOrganizationsUser,
            name);

    private sealed record ReviewActivity(Guid RunbookExecutionId);
}
