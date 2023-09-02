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

namespace StepWise.Controllers;

[Route("api/v{apiVersion:apiVersion}/[controller]")]
[ApiController]
public class RunbooksController : ControllerBase {
    private readonly StepWiseDbContext _db;
    private readonly RunbookService _runbooks;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IAuthorizationService _auth;
    private readonly DocService _docs;

    public RunbooksController(
        StepWiseDbContext context,
        RunbookService runbooks,
        UserManager<ApplicationUser> userManager,
        IAuthorizationService authorizationService,
        DocService docs) {
        _db = context;
        _runbooks = runbooks;
        _userManager = userManager;
        _auth = authorizationService;
        _docs = docs;
    }

    [SwaggerOperation(Summary = "List Runbooks by Org")]
    [HttpGet("/api/v{apiVersion:apiVersion}/orgs/{org:int}/runbooks", Name = "RunbookListByOrg")]
    public async Task<ActionResult<IEnumerable<RunbookDto>>> GetRunbookByOrg(int org) {
        Console.WriteLine("Checking auth");
        Console.WriteLine(User.Dump());
        var authResult = await _auth.AuthorizeAsync(User, org, RunbookOperations.List);
        if (!authResult.Succeeded) return Forbid();

        return (await _db.Runbooks.Where(r => r.OrgId == org).OrderByRank().ToListAsync()).Select(r => RunbookDto.FromEntity(r)).ToList();
    }

    [SwaggerOperation(Summary = "List Runbooks by Org and Workspace")]
    [HttpGet("/api/v{apiVersion:apiVersion}/orgs/{org:int}/{workspace:int}/runbooks", Name = "RunbookListByOrgAndWorkspace")]
    public async Task<ActionResult<IEnumerable<RunbookDto>>> GetRunbookByOrgAndWorkspace(int org, int workspace) {
        var authResult = await _auth.AuthorizeAsync(User, org, RunbookOperations.List);
        if (!authResult.Succeeded) return Forbid();

        return (await _db.Runbooks
            .Where(
                r => r.OrgId == org
                && r.WorkspaceId == workspace)
            .OrderByRank()
            .ToListAsync())
            .Select(r => RunbookDto.FromEntity(r)).ToList();
    }

    [SwaggerOperation(Summary = "Get Runbook by Id")]
    [HttpGet("{id}", Name = "RunbookGet")]
    public async Task<ActionResult<RunbookDto>> GetRunbook(Guid id) {
        var runbook = await _db.Runbooks.FindAsync(id);
        if (runbook == null) return NotFound();

        Console.WriteLine("Heyooo");

        var authResult = await _auth.AuthorizeAsync(User, runbook, RunbookOperations.Read);
        if (!authResult.Succeeded) return Forbid();

        var dto = RunbookDto.FromEntity(runbook);

        return dto;
    }

    [SwaggerOperation(Summary = "Update Runbook")]
    [HttpPut("{id:Guid}", Name = "RunbookUpdate")]
    public async Task<ActionResult<RunbookDto>> UpdateRunbook(Guid id, [Required]RunbookUpdateDto dto) {
        var dbRunbook = await _db.Runbooks.FindAsync(id);
        if (dbRunbook == null) return NotFound();

        var authResult = await _auth.AuthorizeAsync(User, dbRunbook, RunbookOperations.Update);
        if (!authResult.Succeeded) return Forbid();

        if (dto.Name is not null) dbRunbook.Name = dto.Name;


        try {
            await _db.SaveChangesAsync();
            await _runbooks.IndexRunbook(dbRunbook);
        }
        catch (DbUpdateConcurrencyException) {
            if (!RunbookExists(id))
                return NotFound();
            else
                throw;
        }

        return RunbookDto.FromEntity(dbRunbook);
    }

    [Tags("Runbooks", "Orgs")]
    [SwaggerOperation(Summary = "Create Runbook in Org and Workspace")]
    [HttpPost("/api/v{apiVersion:apiVersion}/orgs/{org:int}/{workspace:int}/[controller]", Name = "RunbookCreate")]
    [ProducesResponseType(typeof(RunbookDto), 201)]
    public async Task<ActionResult<RunbookDto>> CreateRunbook(int org, int workspace, [Required]RunbookCreateDto dto) {
        Console.WriteLine(User.Dump());
        var authResult = await _auth.AuthorizeAsync(User, org, RunbookOperations.Create);
        if (!authResult.Succeeded) return Forbid();

        var dbOrg = await _db.Orgs.FindAsync(org);
        if (dbOrg is null) return  NotFound("Org not found.");

        var dbWorkspace = await _db.Workspaces.Where(w => w.OrgId == org && w.Id == workspace).FirstOrDefaultAsync();
        dbWorkspace ??= await _db.Workspaces.Where(w => w.OrgId == org && w.IsDefault).FirstOrDefaultAsync();
        if (dbWorkspace is null) return NotFound("Workspace not found.");

        var parent = await _db.Runbooks.Where(r =>
            r.WorkspaceId == dbWorkspace.Id && r.OrgId == org && r.Id == dto.ParentId
        ).FirstOrDefaultAsync();
        var rankContainerId = parent?.RankContainerId ?? dbWorkspace.RunbookContainerId;

        var userId = Guid.Parse(_userManager.GetUserId(User)!);

        await using var tx = await _db.Database.BeginTransactionAsync();

        var rank = await _db.NextRankAsync(_db.Runbooks, rankContainerId);

        var doc = await _docs.CreateDoc(org, userId, dbWorkspace.Id);

        var workflow = new Workflow {
            OrgId = org,
            AuthorId = userId,
            Name = dto.Name,
            Revisions = new() { new WorkflowRevision {
                OrgId = org,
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
            UserId = userId,
            OrgId = org,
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

        return CreatedAtAction("GetRunbook", new { id = runbook.Id}, RunbookDto.FromEntity(runbook));
    }

    [SwaggerOperation(Summary = "Delete Runbook")]
    [HttpDelete("{id:Guid}", Name = "RunbookDelete")]
    public async Task<IActionResult> DeleteRunbook(Guid id) {
        var dbRunbook = await _db.Runbooks.FindAsync(id);
        if (dbRunbook == null) return NotFound();

        var authResult = await _auth.AuthorizeAsync(User, dbRunbook, RunbookOperations.Delete);
        if (!authResult.Succeeded) return Forbid();

        _db.Runbooks.Remove(dbRunbook);
        await _db.SaveChangesAsync();

        return Ok();
    }

    [AllowAnonymous]
    [SwaggerOperation(Summary = "Delete Runbook")]
    [HttpGet("{id:Guid}/path", Name = "RunbookPath")]
    public async Task<object> GetRunbookPath(Guid id) {
        return await _db.Runbooks.Ancestors(id);
    }

    [SwaggerOperation(Summary = "Move Runbook")]
    [HttpPost("{id:Guid}/move", Name = "RunbookMove")]
    public async Task<ActionResult<RunbookDto>> MoveRunbook(Guid id, [Required]RunbookMoveDto dto) {
        var dbRunbook = await _db.Runbooks.FindAsync(id);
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
    [HttpPost("/api/v{apiVersion:apiVersion}/orgs/{org:int}/runbooks/{id:Guid}/execute", Name = "RunbookExecute")]
    public async Task<ActionResult<RunbookExecutionDto>> ExecuteRunbook(int org, Guid id) {
        var dbRunbook = await _db.Runbooks.FindAsync(id);
        if (dbRunbook is null) return NotFound();

        var authResult = await _auth.AuthorizeAsync(User, dbRunbook, RunbookOperations.Update);
        if (!authResult.Succeeded) return Forbid();

        var runbookEx = await _runbooks.Execute(dbRunbook);
        return RunbookExecutionDto.FromEntity(runbookEx);
    }


    [SwaggerOperation(Summary = "Get Runbook Execution")]
    [HttpGet("/api/v{apiVersion:apiVersion}/orgs/{org:int}/runbook-executions/{id}", Name = "RunbookExecutionGet")]
    public async Task<ActionResult<RunbookExecutionDto>> GetRunbookExecution(int org, Guid id) {
        var authResult = await _auth.AuthorizeAsync(User, org, RunbookOperations.List);
        if (!authResult.Succeeded) return Forbid();

        var dbRunbookEx = await _db.RunbookExecutions
            .Where(e => e.Id == id)
            .Include(e => e.Execution)
            .Select(e => RunbookExecutionDto.FromEntity(e))
            .FirstOrDefaultAsync();
        if (dbRunbookEx is null) return NotFound();

        return dbRunbookEx;
    }

    [SwaggerOperation(Summary = "List Runbook Executions")]
    [HttpGet("/api/v{apiVersion:apiVersion}/orgs/{org:int}/runbooks/{id}/executions", Name = "RunbookExecutionList")]
    public async Task<ActionResult<List<RunbookExecutionDto>>> ListRunbookExecutions(int org, Guid id) {
        var authResult = await _auth.AuthorizeAsync(User, org, RunbookOperations.List);
        var executions = await _db.RunbookExecutions
            .Where(re => re.RunbookId == id)
            .Include(re => re.Execution)
            .OrderByDescending(re => re.CreatedAt)
            .ToListAsync();

        return executions.Select(e => RunbookExecutionDto.FromEntity(e)).ToList();
    }

    [SwaggerOperation(Summary = "Publish Runbook")]
    [HttpPost("/api/v{apiVersion:apiVersion}/orgs/{org:int}/runbooks/{id}/publish", Name = "RunbookPublish")]
    public async Task<ActionResult<bool>> PublishRunbook(int org, Guid id) {
        var dbRunbook = await _db.Runbooks.FindAsync(id);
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
        var publication = new RunbookPublication {
            OrgId = org,
            Runbook = dbRunbook,
            DocSnapshot = doc.Snapshot,
            WorkflowId = dbWorkflow.WorkflowId,
            WorkflowRevision = dbWorkflow.Revision,
        };
        _db.Add(publication);
        await _runbooks.IndexRunbook(dbRunbook);
        await tx.CommitAsync();
        return true;
    }

    [SwaggerOperation(Summary = "Search Runbooks")]
    [HttpGet("/api/v{apiVersion:apiVersion}/orgs/{org:int}/runbooks/search", Name = "RunbookSearch")]
    public async Task<ActionResult<List<RunbookFtsDto>>> SearchRunbook(int org, [Required, FromQuery]string search) {
        var authResult = await _auth.AuthorizeAsync(User, org, RunbookOperations.List);
        if (!authResult.Succeeded) return Forbid();

        if (string.IsNullOrEmpty(search)) return new List<RunbookFtsDto>();

        var results = await _runbooks.Search(org, search);

        return results;
    }

    private bool RunbookExists(Guid id) {
        return _db.Runbooks.Any(e => e.Id == id);
    }

}
