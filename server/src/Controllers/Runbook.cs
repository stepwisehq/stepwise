using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Swashbuckle.AspNetCore.Annotations;

using StepWise.Authorization;
using StepWise.Data.Models;
using StepWise.Data.Extensions;
using StepWise.Dto;
using StepWise.Orchestration;
using StepWise.Services;
using StepWise.Prose.Model;
using StepWise.Json.Extensions;
using System.Text.Json.Nodes;

namespace StepWise.Controllers;

[Route("api/v{apiVersion:apiVersion}/[controller]")]
[ApiController]
public class RunbooksController : ControllerBase {
    private readonly StepWiseDbContext _db;
    private readonly RunbookService _runbooks;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IAuthorizationService _auth;
    private readonly DocService _docs;
    private readonly OrchestrationService _orch;

    public RunbooksController(
        StepWiseDbContext context,
        RunbookService runbooks,
        UserManager<ApplicationUser> userManager,
        IAuthorizationService authorizationService,
        DocService docs,
        OrchestrationService orch) {
        _db = context;
        _runbooks = runbooks;
        _userManager = userManager;
        _auth = authorizationService;
        _docs = docs;
        _orch = orch;
    }

    [SwaggerOperation(Summary = "List Runbooks by Org")]
    [HttpGet("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/runbooks", Name = "RunbookListByOrg")]
    public async Task<ActionResult<IEnumerable<RunbookDto>>> ListRunbooksByOrg(int orgId) {
        Console.WriteLine("Checking auth");
        Console.WriteLine(User.Dump());
        var authResult = await _auth.AuthorizeAsync(User, new OrgKey(orgId), RunbookOperations.List);
        if (!authResult.Succeeded) return Forbid();

        return (await _db.Runbooks.Where(r => r.OrgId == orgId).OrderByRank().ToListAsync()).Select(r => RunbookDto.FromEntity(r)).ToList();
    }

    [SwaggerOperation(Summary = "List Runbooks by Org and Workspace")]
    [HttpGet("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/{workspaceId:int}/runbooks", Name = "RunbookListByOrgAndWorkspace")]
    public async Task<ActionResult<IEnumerable<RunbookDto>>> ListRunbooksByOrgAndWorkspace(int orgId, int workspaceId) {
        var authResult = await _auth.AuthorizeAsync(User, new OrgKey(orgId), RunbookOperations.List);
        if (!authResult.Succeeded) return Forbid();

        return (await _db.Runbooks
            .Where(
                r => r.OrgId == orgId
                && r.WorkspaceId == workspaceId)
            .OrderByRank()
            .ToListAsync())
            .Select(r => RunbookDto.FromEntity(r)).ToList();
    }

    [SwaggerOperation(Summary = "Get Runbook by Id")]
    [HttpGet("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/runbooks/{runbookId:Guid}", Name = "RunbookGet")]
    public async Task<ActionResult<RunbookDto>> GetRunbook(int orgId, Guid runbookId) {
        var runbook = await _db.Runbooks.FindAsync(runbookId);
        if (runbook == null) return NotFound();

        var authResult = await _auth.AuthorizeAsync(User, runbook, RunbookOperations.Read);
        if (!authResult.Succeeded) return Forbid();

        return RunbookDto.FromEntity(runbook);
    }

    [SwaggerOperation(Summary = "Update Runbook")]
    [HttpPut("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/runbooks/{runbookId:Guid}", Name = "RunbookUpdate")]
    public async Task<ActionResult<RunbookDto>> UpdateRunbook(int orgId, Guid runbookId, [Required]RunbookUpdateDto dto) {
        var dbRunbook = await _db.Runbooks.FindAsync(runbookId);
        if (dbRunbook == null) return NotFound();

        var authResult = await _auth.AuthorizeAsync(User, dbRunbook, RunbookOperations.Update);
        if (!authResult.Succeeded) return Forbid();

        if (dto.Name is not null) dbRunbook.Name = dto.Name;

        try {
            await _db.SaveChangesAsync();
            await _runbooks.IndexRunbook(dbRunbook);
        }
        catch (DbUpdateConcurrencyException) {
            if (!RunbookExists(runbookId))
                return NotFound();
            else
                throw;
        }

        return RunbookDto.FromEntity(dbRunbook);
    }

    [Tags("Runbooks", "Orgs")]
    [SwaggerOperation(Summary = "Create Runbook in Org and Workspace")]
    [HttpPost("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/{workspaceId:int}/[controller]", Name = "RunbookCreate")]
    [ProducesResponseType(typeof(RunbookDto), 201)]
    public async Task<ActionResult<RunbookDto>> CreateRunbook(int orgId, int workspaceId, [Required]RunbookCreateDto dto) {
        Console.WriteLine(User.Dump());
        var authResult = await _auth.AuthorizeAsync(User, new OrgKey(orgId), RunbookOperations.Create);
        if (!authResult.Succeeded) return Forbid();

        var dbOrg = await _db.Orgs.FindAsync(orgId);
        if (dbOrg is null) return  NotFound("Org not found.");

        var dbWorkspace = await _db.Workspaces.Where(w => w.OrgId == orgId && w.Id == workspaceId).FirstOrDefaultAsync();
        dbWorkspace ??= await _db.Workspaces.Where(w => w.OrgId == orgId && w.IsDefault).FirstOrDefaultAsync();
        if (dbWorkspace is null) return NotFound("Workspace not found.");

        var parent = await _db.Runbooks.Where(r =>
            r.WorkspaceId == dbWorkspace.Id && r.OrgId == orgId && r.Id == dto.ParentId
        ).FirstOrDefaultAsync();
        var rankContainerId = parent?.RankContainerId ?? dbWorkspace.RunbookContainerId;

        var userId = Guid.Parse(_userManager.GetUserId(User)!);

        await using var tx = await _db.Database.BeginTransactionAsync();

        var rank = await _db.NextRankAsync(_db.Runbooks, rankContainerId);

        var doc = await _docs.CreateDoc(orgId, userId, dbWorkspace.Id);

        var workflow = new Workflow {
            OrgId = orgId,
            AuthorId = userId,
            Name = dto.Name,
            Revisions = new() { new WorkflowRevision {
                OrgId = orgId,
                AuthorId = userId,
                Name = dto.Name,
                Definition = new WorkflowDefinition {
                    StartAt = "Start",
                    Steps = new() {
                        ["Start"] = new PromptStep() {
                            End = true,
                            Comment = "First steps.",
                            Prompts = {
                                ["Approve"] = new ApprovalPrompt() {}
                            }
                        }
                    }
                }
            } }
        };

        var runbook = new Runbook {
            ParentId = dto.ParentId,
            AuthorId = userId,
            OrgId = orgId,
            Workspace = dbWorkspace,
            Name = dto.Name,
            Rank = rank,
            RankContainerId = parent?.RankContainerId ?? dbWorkspace.RunbookContainerId,
            ItemContainer = new ItemContainer(),
            Doc = doc,
            Workflow = workflow,
        };

        _db.Runbooks.Add(runbook);
        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        return CreatedAtAction("GetRunbook", new { orgId = orgId, runbookId = runbook.Id}, RunbookDto.FromEntity(runbook));
    }

    [SwaggerOperation(Summary = "Delete Runbook")]
    [HttpDelete("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/runbooks/{runbookId:Guid}", Name = "RunbookDelete")]
    public async Task<IActionResult> DeleteRunbook(int orgId, Guid runbookId) {
        var dbRunbook = await _db.Runbooks.FindAsync(runbookId);
        if (dbRunbook == null) return NotFound();

        var authResult = await _auth.AuthorizeAsync(User, dbRunbook, RunbookOperations.Delete);
        if (!authResult.Succeeded) return Forbid();

        _db.Runbooks.Remove(dbRunbook);
        await _db.SaveChangesAsync();

        return Ok();
    }

    [SwaggerOperation(Summary = "Get ancestor path for runbook.")]
    [HttpGet("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/runbooks/{runbookId:Guid}/path", Name = "RunbookPath")]
    public async Task<object> GetRunbookPath(int orgId, Guid runbookId) {
        var authResult = await _auth.AuthorizeAsync(User, new OrgKey(orgId), RunbookOperations.List);
        if (!authResult.Succeeded) return Forbid();
        return await _db.Runbooks.Ancestors(runbookId);
    }

    [SwaggerOperation(Summary = "Move Runbook")]
    [HttpPost("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/runbooks/{runbookId:Guid}/move", Name = "RunbookMove")]
    public async Task<ActionResult<RunbookDto>> MoveRunbook(int orgId, Guid runbookId, [Required]RunbookMoveDto dto) {
        var dbRunbook = await _db.Runbooks.FindAsync(runbookId);
        if (dbRunbook is null) return NotFound();

        var authResult = await _auth.AuthorizeAsync(User, dbRunbook, RunbookOperations.Delete);
        if (!authResult.Succeeded) return Forbid();

        var dbTarget = await _db.Runbooks.Where(r =>
            r.Id == dto.TargetId && r.WorkspaceId == dbRunbook.WorkspaceId && r.OrgId == dbRunbook.OrgId
        ).FirstOrDefaultAsync();
        if (dbTarget is null) return NotFound();

        await using var tx = await _db.Database.BeginTransactionAsync();

        var ancestors = await _db.Runbooks.Ancestors(dbTarget.Id);

        Console.WriteLine(ancestors.Dump());

        if (ancestors.Any(a => a.Id == dbRunbook.Id))
            return BadRequest("Cannot move to a child.");

        switch (dto.Operation) {
            case RunbookMoveOp.InsertInto:
                if (ancestors.Count > 2) BadRequest("Cannot move more than three levels deep.");
                dbRunbook.ParentId = dbTarget.Id;
                dbRunbook.RankContainerId = dbTarget.ItemContainerId;
                dbRunbook.Rank = await _db.NextRankAsync(_db.Runbooks, dbRunbook.RankContainerId);
                break;
            case RunbookMoveOp.InsertAfter:
                dbRunbook.ParentId = dbTarget.ParentId;
                dbRunbook.RankContainerId = dbTarget.RankContainerId;
                dbRunbook.Rank = await _db.RankAfterAsync(_db.Runbooks, dbTarget.RankContainerId, dbTarget);
                break;
            case RunbookMoveOp.InsertBefore:
                dbRunbook.ParentId = dbTarget.ParentId;
                dbRunbook.RankContainerId = dbTarget.RankContainerId;
                dbRunbook.Rank = await _db.RankBeforeAsync(_db.Runbooks, dbTarget.RankContainerId, dbTarget);
                break;
        }

        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        return RunbookDto.FromEntity(dbRunbook);
    }

    [SwaggerOperation(Summary = "Execute Runbook")]
    [HttpPost("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/runbooks/{runbookId:Guid}/execute", Name = "RunbookExecute")]
    public async Task<ActionResult<RunbookExecutionDto>> ExecuteRunbook(int orgId, Guid runbookId) {
        var dbRunbook = await _db.Runbooks.FindAsync(runbookId);
        if (dbRunbook is null) return NotFound();

        var authResult = await _auth.AuthorizeAsync(User, dbRunbook, RunbookOperations.Update);
        if (!authResult.Succeeded) return Forbid();

        var runbookEx = await _runbooks.Execute(dbRunbook);
        return RunbookExecutionDto.FromEntity(runbookEx);
    }

    [SwaggerOperation(Summary = "Get Runbook Execution")]
    [HttpGet("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/runbook-executions/{runbookId:Guid}", Name = "RunbookExecutionGet")]
    public async Task<ActionResult<RunbookExecutionDto>> GetRunbookExecution(int orgId, Guid runbookId) {
        var authResult = await _auth.AuthorizeAsync(User, new OrgKey(orgId), RunbookOperations.List);
        if (!authResult.Succeeded) return Forbid();

        var dbRunbookEx = await _db.RunbookExecutions
            .Where(e => e.Id == runbookId)
            .Include(e => e.Execution)
            .Select(e => RunbookExecutionDto.FromEntity(e))
            .FirstOrDefaultAsync();
        if (dbRunbookEx is null) return NotFound();

        return dbRunbookEx;
    }

    [SwaggerOperation(Summary = "List Runbook Executions")]
    [HttpGet("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/runbooks/{runbookId:Guid}/executions", Name = "RunbookExecutionList")]
    public async Task<ActionResult<List<RunbookExecutionDto>>> ListRunbookExecutions(int orgId, Guid runbookId) {
        var authResult = await _auth.AuthorizeAsync(User, new OrgKey(orgId), RunbookOperations.List);
        if (!authResult.Succeeded) return Forbid();

        var executions = await _db.RunbookExecutions
            .Where(re => re.RunbookId == runbookId)
            .Include(re => re.Execution)
            .OrderByDescending(re => re.CreatedAt)
            .ToListAsync();

        return executions.Select(e => RunbookExecutionDto.FromEntity(e)).ToList();
    }

    [SwaggerOperation(Summary = "Publish Runbook")]
    [HttpPost("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/runbooks/{runbookId:Guid}/publish", Name = "RunbookPublish")]
    public async Task<ActionResult<bool>> PublishRunbook(int orgId, Guid runbookId) {
        var userId = Guid.Parse(_userManager.GetUserId(User));
        var dbRunbook = await _db.Runbooks.FindAsync(runbookId);
        if (dbRunbook is null) return NotFound();

        var authResult = await _auth.AuthorizeAsync(User, dbRunbook, RunbookOperations.Update);
        if (!authResult.Succeeded) return Forbid();

        var dbWorkflow = await _db.WorkflowRevisions
            .Where(w => w.WorkflowId == dbRunbook.WorkflowId)
            .OrderByDescending(w => w.Revision)
            .FirstOrDefaultAsync();

        if (dbWorkflow is null) return BadRequest("Runbook workflow not found.");

        await using var tx = await _db.Database.BeginTransactionAsync();

        var doc = await _docs.Publish2(dbRunbook.DocId);

        var schema = await _docs.GetSchemaAsync("v0");
        var docNode = doc.MakeDoc(schema);
        
        var stepNames = new List<string>();
        var stepList = new List<JsonNode>();
        var steps = new Dictionary<string, AbstractStep>();
        docNode.Descendants((Node node, int pos, Node? parent, int foo) => {
            if (node.Type.Name == "swStep") {
                var stepNode = node.Attrs["step"];
                if (stepNode is null) return false;
                stepList.Add(stepNode);
            }
            return false;
        });

        stepList.ForEach(n => n["end"] = false);

        var last = stepList.LastOrDefault();
        if (last is not null) last["end"] = true;

        foreach (var stepNode in stepList) {
            var step = AbstractStep.FromJson(stepNode.LiftTypeDiscriminator("type"));
            var stepName = stepNode["key"].ToString();
            stepNames.Add(stepName);
            steps.Add(stepNode["key"].ToString(), step);
        }

        for (int i = 0; i < stepNames.Count - 1; i++) {
            if (!steps.TryGetValue(stepNames[i], out var step)) continue;
            step.Next = stepNames[i + 1];
        }

        var workflowDef = new WorkflowDefinition() {
            StartAt = stepNames.FirstOrDefault(),
            Steps = steps
        };

        var wfRevision = await _orch.CreateWorkflowRevision(orgId, dbRunbook.WorkflowId, userId, workflowDef);

        var publication = new RunbookPublication {
            OrgId = orgId,
            Runbook = dbRunbook,
            DocSnapshot = doc.Snapshot,
            WorkflowId = wfRevision.WorkflowId,
            WorkflowRevision = wfRevision.Revision,
        };
        _db.Add(publication);
        await _runbooks.IndexRunbook(dbRunbook);
        await tx.CommitAsync();
        return true;
    }

    [SwaggerOperation(Summary = "Search Runbooks")]
    [HttpGet("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/runbooks/search", Name = "RunbookSearch")]
    public async Task<ActionResult<List<RunbookFtsDto>>> SearchRunbook(int orgId, [Required, FromQuery]string search) {
        var authResult = await _auth.AuthorizeAsync(User, new OrgKey(orgId), RunbookOperations.List);
        if (!authResult.Succeeded) return Forbid();

        if (string.IsNullOrEmpty(search)) return new List<RunbookFtsDto>();

        var results = await _runbooks.Search(orgId, search);

        return results;
    }

    private bool RunbookExists(Guid id) {
        return _db.Runbooks.Any(e => e.Id == id);
    }

}
