
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;
using StepWise.Authorization;
using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.Prose.Model;
using StepWise.Server;

namespace StepWise.Services;

public class RunbookService(IUserAccessor user, IAuthorizationService auth, DocService docs, StepWiseDbContext db, OrchestrationService orch) {
    private readonly IAuthorizationService _auth = auth;
    private ClaimsPrincipal User => user.User;
    private readonly DocService _docs = docs;
    private readonly OrchestrationService _orch = orch;
    private readonly StepWiseDbContext _db = db;

    public async Task<RunbookExecution> Execute(Runbook runbook) {
        var doc = await _docs.GetPublishedDoc(runbook.DocId);

        await using var tx = _db.Database.BeginTransaction();

        var execution = await _orch.CreateExecution(runbook.OrgId, runbook.WorkflowId);

        var runbookEx = new RunbookExecution {
            OrgId = runbook.OrgId,
            Runbook = runbook,
            DocSnapshot = doc.Snapshot,
            Execution = execution,
            WorkflowId = execution.Workflow.WorkflowId,
            WorkflowRevision = execution.Workflow.Revision,
        };

        _db.RunbookExecutions.Add(runbookEx);

        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        return runbookEx;
    }

    public async Task IndexRunbook(Runbook runbook) {

        string? text = null;
        List<Guid>? contributorIds = null;

        if (runbook.Doc is not null) {
            var doc = runbook.Doc;
            var schema = await _docs.GetSchemaAsync("v0");
            var node = NodeDto.FromJson(doc.Snapshot.DocJson);
            var docNode = Node.FromJSON(schema, node);
            text = docNode.TextBetween(0, docNode.NodeSize - 2, "\n");
            contributorIds = doc.Snapshot.ContributorIds;
        }

        var fts = new RunbookFts {
            Name = runbook.Name,
            OrgId = runbook.OrgId,
            WorkspaceId = runbook.WorkspaceId,
            AuthorId = runbook.AuthorId,
            RunbookId = runbook.Id,
            DocString = text ?? "",
            ContributorIds = contributorIds ?? new(),
            RunbookCreatedAt = runbook.CreatedAt,
            RunbookUpdatedAt = runbook.UpdatedAt,
        };

        await _db.RunbookFts
            .Upsert(fts)
            .On(f => f.RunbookId)
            .WhenMatched(f => new RunbookFts {
                Name = fts.Name,
                OrgId = fts.OrgId,
                WorkspaceId = fts.WorkspaceId,
                AuthorId = fts.AuthorId,
                RunbookId = fts.RunbookId,
                DocString =  text ?? f.DocString,
                ContributorIds = contributorIds ?? f.ContributorIds,
                RunbookCreatedAt = fts.RunbookCreatedAt,
                RunbookUpdatedAt = fts.RunbookUpdatedAt,
            }).RunAsync();
        await _db.SaveChangesAsync();
    }

    public async Task<List<RunbookFtsDto>> Search(int org, string search) {
        if (string.IsNullOrEmpty(search)) return new List<RunbookFtsDto>();

        var authResult = await _auth.AuthorizeAsync(User, new OrgKey(org), RunbookOperations.List);
        if (!authResult.Succeeded) throw new Exception("Unauthorized");

        if (string.IsNullOrEmpty(search)) return new List<RunbookFtsDto>();

        try {
            var tsquery = (await _db.Database.SqlQuery<NpgsqlTsQuery>($@"
                SELECT (ts_rewrite(
                    (websearch_to_tsquery('english', {search} )::text || ':*')::tsquery,
                    replace('SELECT target,substitute from fts_rewrites WHERE QUERY::tsquery @> target', 'QUERY', quote_literal(websearch_to_tsquery('english', {search} )::text || ':*') )
                ))::tsquery;
            ").ToListAsync()).First();

            Console.WriteLine(tsquery);

            var results = await (
                from r in _db.RunbookFts
                where r.OrgId == org && r.SearchVector.Matches(tsquery)
                select new RunbookFtsDto {
                    OrgId = r.OrgId,
                    WorkspaceId = r.WorkspaceId,
                    Name = r.Name,
                    RunbookId = r.RunbookId,
                    Text = tsquery.GetResultHeadline(r.DocString),
                }).Take(10).ToListAsync();

            return results;
        } catch (PostgresException e) {
            // Syntax error
            if (e.SqlState == "42601")
            return new List<RunbookFtsDto>();
            else throw;
        }
    }
}