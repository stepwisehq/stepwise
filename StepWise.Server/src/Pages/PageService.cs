using System.Diagnostics;
using System.Security.Claims;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using StepWise.Authorization;
using StepWise.Data.Extensions;
using StepWise.Data.Interceptors;
using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.Json.Extensions;
using StepWise.Orchestration;
using StepWise.Pages;
using StepWise.Prose.Model;
using StepWise.Search;
using StepWise.Server;

namespace StepWise.Services;

public class PageService(
    IUserAccessor user,
    IAuthorizationService auth,
    DocService docs,
    StepWiseDbContext db,
    OrchestrationService orchestration,
    PageSearchService pageSearch,
    HttpContextLinkGenerator links) {
    private ClaimsPrincipal User => user.User;

    public Uri GetUrl(int orgId, int workspaceId, Guid pageId) =>
        new(links.GetUiUriByName(PagesFeature.PageViewEndpointName,
            new { orgId, workspaceId, pageId })!);

    public async Task<Page?> Get(int orgId, Guid pageId, CancellationToken cancellationToken = default) {
        if (!(await auth.AuthorizeAsync(User, new OrgKey(orgId), PageOperations.List)).Succeeded)
            throw new UnauthorizedAccessException();

        var page = await db.Pages.Include(page => page.CurrentPublication)
            .SingleOrDefaultAsync(page => page.OrgId == orgId && page.Id == pageId, cancellationToken);
        if (page is null) return null;
        if (!(await auth.AuthorizeAsync(User, page, PageOperations.Read)).Succeeded)
            throw new UnauthorizedAccessException();
        return page;
    }

    public async Task<PagePublication> Publish(Page page, Guid actorId, CancellationToken cancellationToken = default) {
        var started = Stopwatch.GetTimestamp();
        using var activity = PageTelemetry.ActivitySource.StartActivity("page.publish");
        var outcome = PagePublishOutcome.Error;

        try {
            PagePublication publication;

            await using (var transaction = await db.Database.UseExistingOrNewTransaction()) {
                using var loadActivity = PageTelemetry.ActivitySource.StartActivity("page.publish.load");
                var lockedPage = await db.Pages
                    .TagWith(UpdateTags.ForUpdate)
                    .SingleAsync(candidate => candidate.Id == page.Id && candidate.OrgId == page.OrgId, cancellationToken);
                await db.Entry(lockedPage).Reference(candidate => candidate.Doc).LoadAsync(cancellationToken);
                if (lockedPage.WorkflowId is not null)
                    await db.Entry(lockedPage).Reference(candidate => candidate.Workflow).LoadAsync(cancellationToken);

                ValidateAssociations(lockedPage);
                loadActivity?.Stop();

                var doc = await docs.CaptureSnapshot(lockedPage.DocId, cancellationToken: cancellationToken);

                using var validateActivity = PageTelemetry.ActivitySource.StartActivity("page.publish.validate");
                var document = doc.MakeDoc(await docs.GetSchemaAsync("v0"));
                ValidatePageContent(lockedPage, document);
                validateActivity?.Stop();

                WorkflowRevision? workflowRevision = null;
                if (lockedPage.WorkflowId is Guid workflowId) {
                    using var workflowActivity = PageTelemetry.ActivitySource.StartActivity("page.publish.workflow");
                    workflowRevision = await orchestration.CreateWorkflowRevision(
                        lockedPage.OrgId,
                        workflowId,
                        actorId,
                        CompileWorkflow(document),
                        cancellationToken: cancellationToken);
                }

                publication = new PagePublication {
                    OrgId = lockedPage.OrgId,
                    Page = lockedPage,
                    PageId = lockedPage.Id,
                    DocId = doc.Snapshot.DocId,
                    DocVersion = doc.Snapshot.Version,
                    DocSnapshot = doc.Snapshot,
                    WorkflowId = workflowRevision?.WorkflowId,
                    WorkflowRevision = workflowRevision?.Revision,
                    Workflow = workflowRevision,
                    PublishedById = actorId,
                };

                using var persistActivity = PageTelemetry.ActivitySource.StartActivity("page.publish.persist");
                db.PagePublications.Add(publication);
                await db.SaveChangesAsync(cancellationToken);

                lockedPage.CurrentPublicationId = publication.Id;
                lockedPage.CurrentPublication = publication;
                await db.SaveChangesAsync(cancellationToken);
                persistActivity?.Stop();

                using var indexActivity = PageTelemetry.ActivitySource.StartActivity("page.publish.index");
                await IndexPage(lockedPage, document, doc.Snapshot, cancellationToken);
                indexActivity?.Stop();

                using var commitActivity = PageTelemetry.ActivitySource.StartActivity("page.publish.commit");
                await (transaction?.CommitAsync(cancellationToken) ?? Task.CompletedTask);
            }

            outcome = PagePublishOutcome.Success;
            return publication;
        }
        finally {
            PageTelemetry.RecordPublish(outcome, Stopwatch.GetElapsedTime(started), activity);
        }
    }

    public async Task<RunbookExecution> Execute(Page page, CancellationToken cancellationToken = default) {
        var publication = await db.PagePublications.SingleOrDefaultAsync(candidate =>
            candidate.PageId == page.Id && candidate.Id == page.CurrentPublicationId, cancellationToken)
            ?? throw new InvalidOperationException("Runbook has not been published.");

        if (publication.WorkflowId is not Guid workflowId || publication.WorkflowRevision is not int workflowRevision)
            throw new InvalidOperationException("Documents cannot be executed.");

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var execution = await orchestration.CreateExecution(page.OrgId, workflowId, workflowRevision, cancellationToken)
            ?? throw new InvalidOperationException("Published workflow revision not found.");

        var runbookExecution = new RunbookExecution {
            OrgId = page.OrgId,
            Page = page,
            PageId = page.Id,
            Publication = publication,
            PublicationId = publication.Id,
            Run = execution,
        };
        db.RunbookExecutions.Add(runbookExecution);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return runbookExecution;
    }

    public async Task Delete(Page page, CancellationToken cancellationToken = default) {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var embedding = await db.SemanticEmbeddings
            .SingleOrDefaultAsync(candidate => candidate.DocumentId == page.DocId, cancellationToken);
        if (embedding is not null) db.SemanticEmbeddings.Remove(embedding);

        await db.RunbookExecutions
            .Where(execution => execution.PageId == page.Id)
            .ExecuteDeleteAsync(cancellationToken);
        page.CurrentPublication = null;
        page.CurrentPublicationId = null;
        await db.SaveChangesAsync(cancellationToken);
        db.Pages.Remove(page);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public Task IndexPage(
        Page page,
        Node? document = null,
        DocSnapshot? snapshot = null,
        CancellationToken cancellationToken = default) =>
        pageSearch.IndexAsync(page, document, snapshot, cancellationToken);

    public async Task<List<PageFtsDto>> Search(int orgId, string search, CancellationToken cancellationToken = default) {
        if (string.IsNullOrWhiteSpace(search)) return [];
        if (!(await auth.AuthorizeAsync(User, new OrgKey(orgId), PageOperations.List)).Succeeded)
            throw new UnauthorizedAccessException();
        return await pageSearch.SearchAsync(orgId, search, cancellationToken);
    }

    private static void ValidateAssociations(Page page) {
        if (page.Doc.OrgId != page.OrgId || page.Doc.WorkspaceId != page.WorkspaceId)
            throw new InvalidOperationException("Page and document scopes do not match.");
        if (page.Workflow is not null && page.Workflow.OrgId != page.OrgId)
            throw new InvalidOperationException("Page and workflow organizations do not match.");
    }

    private static void ValidatePageContent(Page page, Node document) {
        if (page.WorkflowId is not null) return;
        var invalid = false;
        document.Descendants((node, _, _, _) => {
            invalid |= node.Type.Name is "swStep" or "workflowStep";
            return !invalid;
        });
        if (invalid) throw new InvalidOperationException("Documents cannot contain workflow steps.");
    }

    private static WorkflowSpec CompileWorkflow(Node document) {
        List<JsonNode> nodes = [];
        document.Descendants((node, _, _, _) => {
            if (node.Type.Name is not ("swStep" or "workflowStep")) return false;
            if (node.Attrs["step"] is JsonNode step) nodes.Add(step.DeepClone());
            return false;
        });

        nodes.ForEach(node => node["end"] = false);
        if (nodes.LastOrDefault() is { } last) last["end"] = true;
        var names = new List<string>();
        var steps = new Dictionary<string, AbstractStepSpec>();
        foreach (var node in nodes) {
            var name = node["key"]!.ToString();
            names.Add(name);
            steps.Add(name, AbstractStepSpec.FromJson(node.LiftTypeDiscriminator("type")));
        }
        foreach (var step in steps.Values) step.Next = null;
        for (var index = 0; index < names.Count - 1; index++) steps[names[index]].Next = names[index + 1];
        return new() { StartAt = names.FirstOrDefault(), Steps = steps };
    }
}
