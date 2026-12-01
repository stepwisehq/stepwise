using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StepWise.Data.Models;
using StepWise.Orchestration;
using StepWise.Orchestration.Dto;

namespace StepWise.Server.Tests;

[Collection(ServerIntegrationCollection.Name)]
public class ExecutionInputAuthorizationTests(ServerIntegrationFixture fixture)
{
    private const string StepKey = "Input";
    private readonly CustomWebApplicationFactory<Program> _factory = fixture.Factory;
    private readonly AuthorizationTestContext _authorization = fixture.Authorization;

    [Fact]
    public async Task PostBulkResponse_WithMatchingRouteAndExecution_UpdatesExecution()
    {
        var executionId = await CreateResponseExecutionAsync(
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser,
            "execution-response-a");
        using var client = _authorization.CreateClient(_factory, _authorization.OrganizationAUser);

        var response = await client.PostAsJsonAsync(
            ResponsePath(_authorization.OrganizationAId, executionId),
            new BulkResponseCreateDto {Step = StepKey});

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(await response.Content.ReadFromJsonAsync<bool>());
        var state = await GetExecutionStateAsync(executionId);
        Assert.Equal(RunStatus.Succeeded, state.RunStatus);
        Assert.Equal(StepStatus.Succeeded, state.StepStatus);
        Assert.Equal(_authorization.OrganizationAUser.Id, state.SubmitterId);
        Assert.NotNull(state.SubmittedAt);
    }

    [Fact]
    public async Task PostBulkResponse_WithForeignExecutionInAuthorizedRoute_DeniesWithoutSideEffects()
    {
        var executionId = await CreateResponseExecutionAsync(
            _authorization.OrganizationBId,
            _authorization.OrganizationBUser,
            "execution-response-b");
        using var client = _authorization.CreateClient(_factory, _authorization.BothOrganizationsUser);
        var before = await GetExecutionStateAsync(executionId);

        var response = await client.PostAsJsonAsync(
            ResponsePath(_authorization.OrganizationAId, executionId),
            new BulkResponseCreateDto {Step = StepKey});

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(before, await GetExecutionStateAsync(executionId));
    }

    [Fact]
    public async Task PostBulkResponse_WithoutRouteOrganizationClaim_DeniesWithoutSideEffects()
    {
        var executionId = await CreateResponseExecutionAsync(
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser,
            "execution-response-a");
        using var client = _authorization.CreateClient(_factory, _authorization.OrganizationBUser);
        var before = await GetExecutionStateAsync(executionId);

        var response = await client.PostAsJsonAsync(
            ResponsePath(_authorization.OrganizationAId, executionId),
            new BulkResponseCreateDto {Step = StepKey});

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(before, await GetExecutionStateAsync(executionId));
    }

    [Fact]
    public async Task PostBulkResponse_WithMissingExecution_DeniesWithoutSideEffects()
    {
        using var client = _authorization.CreateClient(_factory, _authorization.OrganizationAUser);
        var before = await GetCountsAsync();

        var response = await client.PostAsJsonAsync(
            ResponsePath(_authorization.OrganizationAId, Guid.NewGuid()),
            new BulkResponseCreateDto {Step = StepKey});

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(before, await GetCountsAsync());
    }

    [Fact]
    public async Task PostBulkResponse_Unauthenticated_DeniesWithoutSideEffects()
    {
        var executionId = await CreateResponseExecutionAsync(
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser,
            "execution-response-a");
        using var client = _factory.CreateClient();
        var before = await GetExecutionStateAsync(executionId);

        var response = await client.PostAsJsonAsync(
            ResponsePath(_authorization.OrganizationAId, executionId),
            new BulkResponseCreateDto {Step = StepKey});

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(before, await GetExecutionStateAsync(executionId));
    }

    [Fact]
    public async Task PostReview_WithMatchingSelectionAndAssignedReviewer_UpdatesExecution()
    {
        var executionId = await CreateReviewExecutionAsync(
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser,
            "execution-review-a");
        using var client = CreateSelectedClient(
            _authorization.OrganizationAUser,
            _authorization.OrganizationAId);

        var response = await client.PostAsJsonAsync(
            ReviewPath(executionId),
            new ReviewCreateDto {StepKey = StepKey, Decision = true});

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(await response.Content.ReadFromJsonAsync<bool>());
        var state = await GetExecutionStateAsync(executionId);
        Assert.Equal(RunStatus.Succeeded, state.RunStatus);
        Assert.Equal(StepStatus.Succeeded, state.StepStatus);
        Assert.True(state.Approved);
        Assert.Equal(_authorization.OrganizationAUser.Id, state.ReviewerId);
        Assert.NotNull(state.ReviewedAt);
    }

    [Fact]
    public async Task PostReview_WithForeignExecutionInAuthorizedSelection_DeniesWithoutSideEffects()
    {
        var executionId = await CreateReviewExecutionAsync(
            _authorization.OrganizationBId,
            _authorization.OrganizationBUser,
            "execution-review-b");
        using var client = CreateSelectedClient(
            _authorization.BothOrganizationsUser,
            _authorization.OrganizationAId);
        var before = await GetExecutionStateAsync(executionId);

        var response = await client.PostAsJsonAsync(
            ReviewPath(executionId),
            new ReviewCreateDto {StepKey = StepKey, Decision = true});

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(before, await GetExecutionStateAsync(executionId));
    }

    [Fact]
    public async Task PostReview_WithoutReviewerAssignment_DeniesWithoutSideEffects()
    {
        var executionId = await CreateReviewExecutionAsync(
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser,
            "execution-review-a");
        using var client = CreateSelectedClient(
            _authorization.BothOrganizationsUser,
            _authorization.OrganizationAId);
        var before = await GetExecutionStateAsync(executionId);

        var response = await client.PostAsJsonAsync(
            ReviewPath(executionId),
            new ReviewCreateDto {StepKey = StepKey, Decision = true});

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal(before, await GetExecutionStateAsync(executionId));
    }

    [Fact]
    public async Task PostReview_WithoutSelectedOrganizationClaim_DeniesWithoutSideEffects()
    {
        var executionId = await CreateReviewExecutionAsync(
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser,
            "execution-review-a");
        using var client = CreateSelectedClient(
            _authorization.OrganizationBUser,
            _authorization.OrganizationAId);
        var before = await GetExecutionStateAsync(executionId);

        var response = await client.PostAsJsonAsync(
            ReviewPath(executionId),
            new ReviewCreateDto {StepKey = StepKey, Decision = true});

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(before, await GetExecutionStateAsync(executionId));
    }

    [Fact]
    public async Task PostReview_WithMissingExecution_DeniesWithoutSideEffects()
    {
        using var client = CreateSelectedClient(
            _authorization.OrganizationAUser,
            _authorization.OrganizationAId);
        var before = await GetCountsAsync();

        var response = await client.PostAsJsonAsync(
            ReviewPath(Guid.NewGuid()),
            new ReviewCreateDto {StepKey = StepKey, Decision = true});

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(before, await GetCountsAsync());
    }

    [Fact]
    public async Task PostReview_Unauthenticated_DeniesWithoutSideEffects()
    {
        var executionId = await CreateReviewExecutionAsync(
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser,
            "execution-review-a");
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("x-sw-org-id", _authorization.OrganizationAId.ToString());
        var before = await GetExecutionStateAsync(executionId);

        var response = await client.PostAsJsonAsync(
            ReviewPath(executionId),
            new ReviewCreateDto {StepKey = StepKey, Decision = true});

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(before, await GetExecutionStateAsync(executionId));
    }

    private HttpClient CreateSelectedClient(AuthorizationTestUser user, int selectedOrganizationId)
    {
        var client = _authorization.CreateClient(_factory, user);
        client.DefaultRequestHeaders.Add("x-sw-org-id", selectedOrganizationId.ToString());
        return client;
    }

    private Task<Guid> CreateResponseExecutionAsync(
        int organizationId,
        AuthorizationTestUser user,
        string name) =>
        AuthorizationTestExecutions.CreateAsync(
            _factory,
            _authorization,
            organizationId,
            user,
            name,
            AuthorizationTestWorkflows.ResponseSpec());

    private Task<Guid> CreateReviewExecutionAsync(
        int organizationId,
        AuthorizationTestUser user,
        string name) =>
        AuthorizationTestExecutions.CreateAsync(
            _factory,
            _authorization,
            organizationId,
            user,
            name,
            AuthorizationTestWorkflows.ReviewSpec(user.Email));

    private async Task<InputExecutionState> GetExecutionStateAsync(Guid executionId)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var execution = await db.Runs
            .Include(candidate => candidate.Steps)
            .SingleAsync(candidate => candidate.Id == executionId);
        var step = Assert.IsType<InputStep>(Assert.Single(execution.Steps));
        return new(
            execution.Status,
            step.Status,
            step.SubmitterId,
            step.SubmittedAt,
            step.Approved,
            step.ReviewerId,
            step.ReviewedAt,
            await db.Runs.CountAsync(),
            await db.Jobs.CountAsync(),
            await db.RunData.CountAsync());
    }

    private async Task<(int Runs, int Jobs, int Data)> GetCountsAsync()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        return (
            await db.Runs.CountAsync(),
            await db.Jobs.CountAsync(),
            await db.RunData.CountAsync());
    }

    private static string ResponsePath(int organizationId, Guid executionId) =>
        $"/api/v1/orgs/{organizationId}/executions/{executionId}/responses-bulk";

    private static string ReviewPath(Guid executionId) =>
        $"/api/v1/executions/{executionId}/review";

    private sealed record InputExecutionState(
        RunStatus RunStatus,
        StepStatus StepStatus,
        Guid? SubmitterId,
        DateTime? SubmittedAt,
        bool? Approved,
        Guid? ReviewerId,
        DateTime? ReviewedAt,
        int RunCount,
        int JobCount,
        int DataCount);
}
