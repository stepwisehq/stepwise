using System.Net;
using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.Orchestration;
using StepWise.Authorization;
using StepWise.Security;
using StepWise.Server;
using StepWise.Services;

namespace StepWise.Server.Tests;

[Collection(ServerIntegrationCollection.Name)]
public class PageAuthorizationTests(ServerIntegrationFixture fixture)
{
    private readonly CustomWebApplicationFactory<Program> _factory = fixture.Factory;
    private readonly AuthorizationTestContext _authorization = fixture.Authorization;

    [Fact]
    public async Task PageOperations_WithMatchingRoute_SucceedWithinOrganization()
    {
        var parent = await CreatePageAsync(
            _authorization.OrganizationAId,
            "page-parent-a");
        var page = await AuthorizationTestPages.CreateAsync(
            _factory,
            _authorization,
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser,
            "page-child-a",
            parent.WorkspaceId,
            parent.Id);
        var target = await CreatePageAsync(
            _authorization.OrganizationAId,
            "page-target-a");
        using var client = _authorization.CreateClient(_factory, _authorization.OrganizationAUser);

        var get = await client.GetAsync(PagePath(_authorization.OrganizationAId, page.Id));
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);

        var update = await client.PutAsJsonAsync(
            PagePath(_authorization.OrganizationAId, page.Id),
            new PageUpdateDto {Name = "page-updated-a"});
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        var path = await client.GetAsync(
            $"{PagePath(_authorization.OrganizationAId, page.Id)}/path");
        Assert.Equal(HttpStatusCode.OK, path.StatusCode);
        var ancestors = await path.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains(ancestors.EnumerateArray(), item => item.GetProperty("id").GetGuid() == parent.Id);
        Assert.Contains(ancestors.EnumerateArray(), item => item.GetProperty("id").GetGuid() == page.Id);

        var move = await client.PostAsJsonAsync(
            $"{PagePath(_authorization.OrganizationAId, page.Id)}/move",
            new PageMoveDto {TargetId = target.Id, Operation = PageMoveOp.InsertInto});
        Assert.Equal(HttpStatusCode.OK, move.StatusCode);
        var moved = await move.Content.ReadFromJsonAsync<PageDto>();
        Assert.Equal(target.Id, moved?.ParentId);

        await AddRunbookStepAsync(page);
        var publish = await client.PostAsync(
            $"{PagePath(_authorization.OrganizationAId, page.Id)}/publish",
            null);
        Assert.Equal(HttpStatusCode.OK, publish.StatusCode);

        var execute = await client.PostAsync(
            $"{PagePath(_authorization.OrganizationAId, page.Id)}/execute",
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
            $"{PagePath(_authorization.OrganizationAId, page.Id)}/executions");
        Assert.Equal(HttpStatusCode.OK, listExecutions.StatusCode);
        var executions = await listExecutions.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains(executions.EnumerateArray(), item =>
            item.GetProperty("id").GetGuid() == runbookExecutionId);

        var disposable = await CreatePageAsync(
            _authorization.OrganizationAId,
            "page-delete-a");
        var delete = await client.DeleteAsync(
            PagePath(_authorization.OrganizationAId, disposable.Id));
        Assert.Equal(HttpStatusCode.OK, delete.StatusCode);
        Assert.False(await PageExistsAsync(disposable.Id));
    }

    [Fact]
    public async Task CreatePage_WithForeignExplicitWorkspace_DeniesWithoutSideEffects()
    {
        var foreignWorkspaceId = await AuthorizationTestPages.GetDefaultWorkspaceIdAsync(
            _factory,
            _authorization.OrganizationBId);
        using var client = _authorization.CreateClient(_factory, _authorization.BothOrganizationsUser);
        var before = await GetCreationCountsAsync();

        var response = await client.PostAsJsonAsync(
            $"/api/v1/orgs/{_authorization.OrganizationAId}/{foreignWorkspaceId}/pages",
            new PageCreateDto {Name = "foreign-workspace"});

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(before, await GetCreationCountsAsync());
    }

    [Fact]
    public async Task DocumentPage_PublishesWithoutWorkflow_AndCannotExecute()
    {
        var workflowCount = await CountWorkflowsAsync();
        var page = await AuthorizationTestPages.CreateAsync(
            _factory,
            _authorization,
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser,
            "document-a",
            isRunbook: false);
        using var client = _authorization.CreateClient(_factory, _authorization.OrganizationAUser);

        Assert.False(page.IsRunbook);
        Assert.Null(page.WorkflowRef);
        Assert.Equal(workflowCount, await CountWorkflowsAsync());

        var publish = await client.PostAsync($"{PagePath(page.OrgId, page.Id)}/publish", null);
        publish.EnsureSuccessStatusCode();
        var publication = (await publish.Content.ReadFromJsonAsync<PagePublicationDto>())!;

        Assert.Equal(page.DocId, publication.Doc.Id);
        Assert.Equal(0, publication.Doc.Version);
        Assert.Null(publication.WorkflowRef);

        var execute = await client.PostAsync($"{PagePath(page.OrgId, page.Id)}/execute", null);
        Assert.Equal(HttpStatusCode.BadRequest, execute.StatusCode);

        var refreshed = await client.GetFromJsonAsync<PageDto>(PagePath(page.OrgId, page.Id));
        Assert.Equal(publication.Id, refreshed!.CurrentPublication!.Id);
    }

    [Fact]
    public async Task RunbookExecutions_PinTheirPublicationAndWorkflowRevision()
    {
        var page = await CreatePageAsync(_authorization.OrganizationAId, "publication-pinning-a");
        await AddRunbookStepAsync(page);
        using var client = _authorization.CreateClient(_factory, _authorization.OrganizationAUser);

        var firstPublish = await client.PostAsync($"{PagePath(page.OrgId, page.Id)}/publish", null);
        firstPublish.EnsureSuccessStatusCode();
        var firstPublication = (await firstPublish.Content.ReadFromJsonAsync<PagePublicationDto>())!;
        var firstExecute = await client.PostAsync($"{PagePath(page.OrgId, page.Id)}/execute", null);
        firstExecute.EnsureSuccessStatusCode();
        var firstExecution = await firstExecute.Content.ReadFromJsonAsync<JsonElement>();

        var secondPublish = await client.PostAsync($"{PagePath(page.OrgId, page.Id)}/publish", null);
        secondPublish.EnsureSuccessStatusCode();
        var secondPublication = (await secondPublish.Content.ReadFromJsonAsync<PagePublicationDto>())!;
        var secondExecute = await client.PostAsync($"{PagePath(page.OrgId, page.Id)}/execute", null);
        secondExecute.EnsureSuccessStatusCode();
        var secondExecution = await secondExecute.Content.ReadFromJsonAsync<JsonElement>();

        Assert.NotEqual(firstPublication.Id, secondPublication.Id);
        Assert.Equal(firstPublication.Id, firstExecution.GetProperty("publicationId").GetGuid());
        Assert.Equal(secondPublication.Id, secondExecution.GetProperty("publicationId").GetGuid());
        Assert.Equal(firstPublication.Doc.Id, firstExecution.GetProperty("docId").GetGuid());
        Assert.Equal(firstPublication.Doc.Version, firstExecution.GetProperty("docVersion").GetInt32());
        Assert.Equal(secondPublication.Doc.Id, secondExecution.GetProperty("docId").GetGuid());
        Assert.Equal(secondPublication.Doc.Version, secondExecution.GetProperty("docVersion").GetInt32());
        var firstWorkflow = firstExecution.GetProperty("workflowRef");
        var secondWorkflow = secondExecution.GetProperty("workflowRef");
        Assert.Equal(firstPublication.WorkflowRef!.Id, firstWorkflow.GetProperty("id").GetGuid());
        Assert.Equal(firstPublication.WorkflowRef.Revision, firstWorkflow.GetProperty("revision").GetInt32());
        Assert.Equal(secondPublication.WorkflowRef!.Id, secondWorkflow.GetProperty("id").GetGuid());
        Assert.Equal(secondPublication.WorkflowRef.Revision, secondWorkflow.GetProperty("revision").GetInt32());
        Assert.True(secondWorkflow.GetProperty("revision").GetInt32() > firstWorkflow.GetProperty("revision").GetInt32());
    }

    [Fact]
    public async Task PublishRunbook_AfterRemovingAllSteps_PreservesEarlierPublicationAndExecution()
    {
        var page = await CreatePageAsync(_authorization.OrganizationAId, "empty-runbook-release");
        await AddRunbookStepAsync(page);
        using var client = _authorization.CreateClient(_factory, _authorization.OrganizationAUser);

        var firstPublish = await client.PostAsync($"{PagePath(page.OrgId, page.Id)}/publish", null);
        firstPublish.EnsureSuccessStatusCode();
        var firstPublication = (await firstPublish.Content.ReadFromJsonAsync<PagePublicationDto>())!;
        var execute = await client.PostAsync($"{PagePath(page.OrgId, page.Id)}/execute", null);
        execute.EnsureSuccessStatusCode();
        JsonSerializerOptions jsonOptions = new(JsonSerializerDefaults.Web) {
            Converters = { new JsonStringEnumConverter() },
        };
        var firstExecution = (await execute.Content.ReadFromJsonAsync<RunbookExecutionDto>(jsonOptions))!;

        await AddDraftSnapshotAsync(page.DocId, JsonSerializer.SerializeToElement(new { type = "doc" }));
        var republish = await client.PostAsync($"{PagePath(page.OrgId, page.Id)}/publish", null);
        republish.EnsureSuccessStatusCode();
        var emptyPublication = (await republish.Content.ReadFromJsonAsync<PagePublicationDto>())!;
        Assert.NotEqual(firstPublication.Id, emptyPublication.Id);
        Assert.True(emptyPublication.Doc.Version > firstPublication.Doc.Version);
        Assert.NotNull(emptyPublication.WorkflowRef);
        Assert.True(emptyPublication.WorkflowRef.Revision > firstPublication.WorkflowRef!.Revision);

        var rejectedExecution = await client.PostAsync($"{PagePath(page.OrgId, page.Id)}/execute", null);
        Assert.Equal(HttpStatusCode.BadRequest, rejectedExecution.StatusCode);
        Assert.Contains("without steps", await rejectedExecution.Content.ReadAsStringAsync());
        var retainedExecution = await client.GetFromJsonAsync<RunbookExecutionDto>(
            RunbookExecutionPath(page.OrgId, firstExecution.Id), jsonOptions);
        Assert.Equivalent(new {
            firstExecution.PublicationId,
            firstExecution.DocId,
            firstExecution.DocVersion,
            firstExecution.WorkflowRef,
            firstExecution.ExecutionId,
        }, retainedExecution);

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var currentPublicationId = await db.Pages.Where(candidate => candidate.Id == page.Id)
            .Select(candidate => candidate.CurrentPublicationId).SingleAsync();
        Assert.Equal(emptyPublication.Id, currentPublicationId);
        Assert.Equal(2, await db.PagePublications.CountAsync(candidate => candidate.PageId == page.Id));
        Assert.Equal(1, await db.RunbookExecutions.CountAsync(candidate => candidate.PageId == page.Id));
        var revision = await db.WorkflowRevisions.SingleAsync(candidate =>
            candidate.WorkflowId == emptyPublication.WorkflowRef.Id && candidate.Revision == emptyPublication.WorkflowRef.Revision);
        Assert.Empty(revision.Definition.Steps);
        Assert.Null(revision.Definition.StartAt);
    }

    [Fact]
    public async Task DeleteExecutedRunbook_RemovesPageOwnedRecordsAndRetainsReusableResources()
    {
        var page = await CreatePageAsync(_authorization.OrganizationAId, "delete-executed-runbook");
        await AddRunbookStepAsync(page);
        using var client = _authorization.CreateClient(_factory, _authorization.OrganizationAUser);

        var publish = await client.PostAsync($"{PagePath(page.OrgId, page.Id)}/publish", null);
        publish.EnsureSuccessStatusCode();
        var publication = (await publish.Content.ReadFromJsonAsync<PagePublicationDto>())!;
        var execute = await client.PostAsync($"{PagePath(page.OrgId, page.Id)}/execute", null);
        execute.EnsureSuccessStatusCode();
        var execution = await execute.Content.ReadFromJsonAsync<JsonElement>();

        var delete = await client.DeleteAsync(PagePath(page.OrgId, page.Id));
        delete.EnsureSuccessStatusCode();

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        Assert.False(await db.Pages.AnyAsync(candidate => candidate.Id == page.Id));
        Assert.False(await db.PagePublications.AnyAsync(candidate => candidate.PageId == page.Id));
        Assert.False(await db.RunbookExecutions.AnyAsync(candidate => candidate.PageId == page.Id));
        Assert.False(await db.PageFts.AnyAsync(candidate => candidate.PageId == page.Id));
        Assert.True(await db.Docs.AnyAsync(candidate => candidate.Id == page.DocId));
        Assert.True(await db.Workflows.AnyAsync(candidate => candidate.Id == publication.WorkflowRef!.Id));
        Assert.True(await db.Runs.AnyAsync(candidate => candidate.Id == execution.GetProperty("executionId").GetGuid()));
    }

    [Fact]
    public async Task CreatePage_WithForeignParent_DeniesWithoutSideEffects()
    {
        var foreignParent = await CreatePageAsync(
            _authorization.OrganizationBId,
            "page-parent-b",
            _authorization.BothOrganizationsUser);
        var workspaceId = await AuthorizationTestPages.GetDefaultWorkspaceIdAsync(
            _factory,
            _authorization.OrganizationAId);
        using var client = _authorization.CreateClient(_factory, _authorization.BothOrganizationsUser);
        var before = await GetCreationCountsAsync();

        var response = await client.PostAsJsonAsync(
            $"/api/v1/orgs/{_authorization.OrganizationAId}/{workspaceId}/pages",
            new PageCreateDto {Name = "foreign-parent", ParentId = foreignParent.Id});

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(before, await GetCreationCountsAsync());
    }

    [Fact]
    public async Task PageMutations_WithForeignPageInAuthorizedRoute_DenyWithoutSideEffects()
    {
        var foreign = await CreatePageAsync(
            _authorization.OrganizationBId,
            "foreign-page-b",
            _authorization.BothOrganizationsUser);
        var target = await CreatePageAsync(
            _authorization.OrganizationAId,
            "move-target-a",
            _authorization.BothOrganizationsUser);
        using var client = _authorization.CreateClient(_factory, _authorization.BothOrganizationsUser);
        var before = await GetPageStateAsync(foreign.Id);

        var get = await client.GetAsync(PagePath(_authorization.OrganizationAId, foreign.Id));
        var update = await client.PutAsJsonAsync(
            PagePath(_authorization.OrganizationAId, foreign.Id),
            new PageUpdateDto {Name = "unauthorized-name"});
        var path = await client.GetAsync(
            $"{PagePath(_authorization.OrganizationAId, foreign.Id)}/path");
        var move = await client.PostAsJsonAsync(
            $"{PagePath(_authorization.OrganizationAId, foreign.Id)}/move",
            new PageMoveDto {TargetId = target.Id, Operation = PageMoveOp.InsertInto});
        var publish = await client.PostAsync(
            $"{PagePath(_authorization.OrganizationAId, foreign.Id)}/publish",
            null);
        var execute = await client.PostAsync(
            $"{PagePath(_authorization.OrganizationAId, foreign.Id)}/execute",
            null);
        var delete = await client.DeleteAsync(PagePath(_authorization.OrganizationAId, foreign.Id));

        Assert.All(new[] {get, update, path, move, publish, execute, delete}, response =>
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode));
        Assert.Equal(before, await GetPageStateAsync(foreign.Id));
    }

    [Fact]
    public async Task RunbookExecutionReads_WithForeignRoute_DenyWithoutContent()
    {
        var page = await CreatePageAsync(
            _authorization.OrganizationBId,
            "page-execution-b",
            _authorization.BothOrganizationsUser);
        await AddRunbookStepAsync(page);
        using var organizationBClient = _authorization.CreateClient(
            _factory,
            _authorization.BothOrganizationsUser);
        var publish = await organizationBClient.PostAsync(
            $"{PagePath(_authorization.OrganizationBId, page.Id)}/publish",
            null);
        publish.EnsureSuccessStatusCode();
        var execute = await organizationBClient.PostAsync(
            $"{PagePath(_authorization.OrganizationBId, page.Id)}/execute",
            null);
        Assert.True(
            execute.IsSuccessStatusCode,
            $"Expected successful execution, received {execute.StatusCode}: {await execute.Content.ReadAsStringAsync()}");
        var execution = await execute.Content.ReadFromJsonAsync<JsonElement>();
        var runbookExecutionId = execution.GetProperty("id").GetGuid();

        var get = await organizationBClient.GetAsync(
            RunbookExecutionPath(_authorization.OrganizationAId, runbookExecutionId));
        var list = await organizationBClient.GetAsync(
            $"{PagePath(_authorization.OrganizationAId, page.Id)}/executions");

        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, list.StatusCode);
        Assert.DoesNotContain(runbookExecutionId.ToString(), await get.Content.ReadAsStringAsync());
        Assert.DoesNotContain(runbookExecutionId.ToString(), await list.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task GetPath_WithForeignMalformedAncestor_DoesNotTraverseOutsideOrganization()
    {
        var child = await CreatePageAsync(
            _authorization.OrganizationAId,
            "malformed-child-a",
            _authorization.BothOrganizationsUser);
        var foreignParent = await CreatePageAsync(
            _authorization.OrganizationBId,
            "malformed-parent-b",
            _authorization.BothOrganizationsUser);
        await SetParentAsync(child.Id, foreignParent.Id);
        using var client = _authorization.CreateClient(_factory, _authorization.BothOrganizationsUser);

        var response = await client.GetAsync(
            $"{PagePath(_authorization.OrganizationAId, child.Id)}/path");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var path = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains(path.EnumerateArray(), item => item.GetProperty("id").GetGuid() == child.Id);
        Assert.DoesNotContain(path.EnumerateArray(), item => item.GetProperty("id").GetGuid() == foreignParent.Id);
    }

    [Fact]
    public async Task GetPage_WithoutRouteOrganizationClaim_DeniesWithoutContent()
    {
        var page = await CreatePageAsync(
            _authorization.OrganizationAId,
            "page-a");
        using var client = _authorization.CreateClient(_factory, _authorization.OrganizationBUser);

        var response = await client.GetAsync(PagePath(_authorization.OrganizationAId, page.Id));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.DoesNotContain(page.Id.ToString(), await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task GetPage_Unauthenticated_DeniesWithoutContent()
    {
        var page = await CreatePageAsync(
            _authorization.OrganizationAId,
            "page-a");
        using var client = _factory.CreateClient();

        var response = await client.GetAsync(PagePath(_authorization.OrganizationAId, page.Id));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetPage_ResourceReadDenied_ThrowsUnauthorizedAccess()
    {
        var page = await CreatePageAsync(_authorization.OrganizationAId, "read-denied");
        await using var factory = _factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.AddSingleton<IAuthorizationHandler, DenyPageReadHandler>()));
        await using var scope = factory.Services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<UserAccessor>().SetUser(new ClaimsPrincipal(
            new ClaimsIdentity([new Claim(SWClaimTypes.Org, page.OrgId.ToString())], "Test")));
        var pages = scope.ServiceProvider.GetRequiredService<PageService>();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => pages.Get(page.OrgId, page.Id));
    }

    private class DenyPageReadHandler : AuthorizationHandler<PageOperationRequirement, Page>
    {
        protected override Task HandleRequirementAsync(AuthorizationHandlerContext context,
            PageOperationRequirement requirement, Page resource)
        {
            if (requirement == PageOperations.Read) context.Fail();
            return Task.CompletedTask;
        }
    }

    private Task<PageDto> CreatePageAsync(
        int organizationId,
        string name,
        AuthorizationTestUser? user = null) =>
        AuthorizationTestPages.CreateAsync(
            _factory,
            _authorization,
            organizationId,
            user ?? _authorization.OrganizationAUser,
            name);

    private async Task AddRunbookStepAsync(PageDto page)
    {
        var stepId = Guid.NewGuid();
        var document = JsonSerializer.SerializeToElement(new {
            type = "doc",
            content = new object[] {
                new {
                    type = "swStep",
                    attrs = new {
                        id = stepId,
                        step = new {
                            type = "Task",
                            key = "Task",
                            id = stepId,
                            task = "TestTask",
                            end = true,
                        },
                    },
                    content = new[] {new {type = "paragraph"}},
                },
            },
        });

        await AddDraftSnapshotAsync(page.DocId, document);
    }

    private async Task AddDraftSnapshotAsync(Guid docId, JsonElement document)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var version = await db.DocSnapshots
            .Where(snapshot => snapshot.DocId == docId)
            .MaxAsync(snapshot => snapshot.Version) + 1;
        db.DocSnapshots.Add(new() {
            DocId = docId,
            Version = version,
            IsPublished = false,
            DocJson = document,
        });
        await db.SaveChangesAsync();
    }

    private async Task SetParentAsync(Guid pageId, Guid parentId)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        await db.Pages
            .Where(page => page.Id == pageId)
            .ExecuteUpdateAsync(update => update.SetProperty(page => page.ParentId, parentId));
    }

    private async Task<bool> PageExistsAsync(Guid pageId)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        return await db.Pages.AnyAsync(page => page.Id == pageId);
    }

    private async Task<int> CountWorkflowsAsync()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        return await db.Workflows.CountAsync();
    }

    private async Task<CreationCounts> GetCreationCountsAsync()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        return new(
            await db.Pages.CountAsync(),
            await db.Docs.CountAsync(),
            await db.Workflows.CountAsync());
    }

    private async Task<PageState> GetPageStateAsync(Guid pageId)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var page = await db.Pages.SingleAsync(candidate => candidate.Id == pageId);
        return new(
            page.Name,
            page.ParentId,
            await db.WorkflowRevisions.CountAsync(revision => revision.WorkflowId == page.WorkflowId),
            await db.PagePublications.CountAsync(publication => publication.Page.Id == pageId),
            await db.RunbookExecutions.CountAsync(run => run.PageId == pageId),
            await db.Runs.CountAsync(run => run.Workflow.WorkflowId == page.WorkflowId));
    }

    private static string PagePath(int organizationId, Guid pageId) =>
        $"/api/v1/orgs/{organizationId}/pages/{pageId}";

    private static string RunbookExecutionPath(int organizationId, Guid executionId) =>
        $"/api/v1/orgs/{organizationId}/runbook-executions/{executionId}";

    private sealed record CreationCounts(int Pages, int Docs, int Workflows);

    private sealed record PageState(
        string Name,
        Guid? ParentId,
        int Revisions,
        int Publications,
        int PageRuns,
        int Runs);
}
