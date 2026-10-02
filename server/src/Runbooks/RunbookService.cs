using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using StepWise.Authorization;
using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.Prose.Model;
using StepWise.Search;
using StepWise.Server;

namespace StepWise.Services;

public class RunbookService(
    IUserAccessor user,
    IAuthorizationService auth,
    DocService docs,
    StepWiseDbContext db,
    OrchestrationService orch,
    RunbookSearchService runbookSearch) {
    private ClaimsPrincipal User => user.User;

    public async Task<RunbookRun> Execute(Runbook runbook) {
        var doc = await docs.GetPublishedDoc(runbook.DocId);

        await using var tx = db.Database.BeginTransaction();

        var execution = await orch.CreateExecution(runbook.OrgId, runbook.WorkflowId)
            ?? throw new InvalidOperationException("Runbook workflow not found.");

        var runbookEx = new RunbookRun {
            OrgId = runbook.OrgId,
            Runbook = runbook,
            DocSnapshot = doc.Snapshot,
            Run = execution,
            WorkflowId = execution.Workflow.WorkflowId,
            WorkflowRevision = execution.Workflow.Revision,
        };

        db.RunbookRuns.Add(runbookEx);

        await db.SaveChangesAsync();
        await tx.CommitAsync();

        return runbookEx;
    }

    public Task IndexRunbook(
        Runbook runbook,
        Node? document = null,
        DocSnapshot? snapshot = null,
        CancellationToken cancellationToken = default) =>
        runbookSearch.IndexAsync(runbook, document, snapshot, cancellationToken);

    public async Task<List<RunbookFtsDto>> Search(
        int org,
        string search,
        CancellationToken cancellationToken = default) {
        if (string.IsNullOrWhiteSpace(search)) return [];

        var authResult = await auth.AuthorizeAsync(User, new OrgKey(org), RunbookOperations.List);
        if (!authResult.Succeeded) throw new Exception("Unauthorized");

        return await runbookSearch.SearchAsync(org, search, cancellationToken);
    }
}
