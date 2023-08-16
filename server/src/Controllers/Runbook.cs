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
    private readonly StepWiseDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IAuthorizationService _auth;
    private readonly DocService _docs;

    public RunbooksController(
        StepWiseDbContext context,
        UserManager<ApplicationUser> userManager,
        IAuthorizationService authorizationService,
        DocService docs) {
        _context = context;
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

        return (await _context.Runbooks.Where(r => r.OrgId == org).OrderByRank().ToListAsync()).Select(r => RunbookDto.FromEntity(r)).ToList();
    }

    [SwaggerOperation(Summary = "List Runbooks by Org and Workspace")]
    [HttpGet("/api/v{apiVersion:apiVersion}/orgs/{org:int}/{workspace:int}/runbooks", Name = "RunbookListByOrgAndWorkspace")]
    public async Task<ActionResult<IEnumerable<RunbookDto>>> GetRunbookByOrgAndWorkspace(int org, int workspace) {
        var authResult = await _auth.AuthorizeAsync(User, org, RunbookOperations.List);
        if (!authResult.Succeeded) return Forbid();

        return (await _context.Runbooks
            .Where(
                r => r.OrgId == org
                && r.WorkspaceId == workspace)
            .OrderByRank()
            .ToListAsync())
            .Select(r => RunbookDto.FromEntity(r)).ToList();
    }

    [SwaggerOperation(Summary = "Get Runbook by Id")]
    [HttpGet("{id}", Name = "RunbookGet")]
    public async Task<ActionResult<RunbookDto>> GetRunbook(int id) {
        var runbook = await _context.Runbooks.FindAsync(id);
        if (runbook == null) return NotFound();

        Console.WriteLine("Heyooo");

        var authResult = await _auth.AuthorizeAsync(User, runbook, RunbookOperations.Read);
        if (!authResult.Succeeded) return Forbid();

        var dto = RunbookDto.FromEntity(runbook);

        return dto;
    }

    [SwaggerOperation(Summary = "Update Runbook")]
    [HttpPut("{id}", Name = "RunbookUpdate")]
    public async Task<ActionResult<RunbookDto>> PutRunbook(int id, [Required]RunbookUpdateDto dto) {
        var dbRunbook = await _context.Runbooks.FindAsync(id);
        if (dbRunbook == null) return NotFound();

        var authResult = await _auth.AuthorizeAsync(User, dbRunbook, RunbookOperations.Update);
        if (!authResult.Succeeded) return Forbid();

        if (dto.Name is not null) dbRunbook.Name = dto.Name;

        try {
            await _context.SaveChangesAsync();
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

        var dbOrg = await _context.Orgs.FindAsync(org);
        if (dbOrg is null) return  NotFound("Org not found.");

        var dbWorkspace = await _context.Workspaces.Where(w => w.OrgId == org && w.Id == workspace).FirstOrDefaultAsync();
        dbWorkspace ??= await _context.Workspaces.Where(w => w.OrgId == org && w.IsDefault).FirstOrDefaultAsync();
        if (dbWorkspace is null) return NotFound("Workspace not found.");

        var parent = await _context.Runbooks.Where(r =>
            r.WorkspaceId == dbWorkspace.Id && r.OrgId == org && r.Id == dto.ParentId
        ).FirstOrDefaultAsync();
        var rankContainerId = parent?.RankContainerId ?? dbWorkspace.RunbookContainerId;

        var userId = Guid.Parse(_userManager.GetUserId(User)!);

        await using var tx = await _context.Database.BeginTransactionAsync();

        var rank = await _context.NextRankAsync(_context.Runbooks, rankContainerId);

        var doc = await _docs.CreateDoc(org, userId, dbWorkspace.Id);

        var runbook = new Runbook {
            Id = 0,
            ParentId = dto.ParentId,
            UserId = userId,
            OrgId = org,
            Workspace = dbWorkspace,
            Name = dto.Name,
            Rank = rank,
            RankContainerId = parent?.RankContainerId ?? dbWorkspace.RunbookContainerId,
            ItemContainer = new ItemContainer(),
            Doc = doc,
            Workflow = new Workflow {
                OrgId = org,
                Name = dto.Name,
                Definition = new WorkflowDefinition {
                    StartAt = "Start",
                    States = new() {
                        ["Start"] = new PromptStep() {
                            End = true,
                            Comment = "First steps.",
                            Prompts = {
                                ["Approve"] = new ApprovalPrompt() {}
                            }
                        }
                    }
                }
            }
        };

        _context.Runbooks.Add(runbook);
        await _context.SaveChangesAsync();
        await tx.CommitAsync();

        return CreatedAtAction("GetRunbook", new { id = runbook.Id}, RunbookDto.FromEntity(runbook));
    }

    [SwaggerOperation(Summary = "Delete Runbook")]
    [HttpDelete("{id}", Name = "RunbookDelete")]
    public async Task<IActionResult> DeleteRunbook(int id) {
        var dbRunbook = await _context.Runbooks.FindAsync(id);
        if (dbRunbook == null) return NotFound();

        var authResult = await _auth.AuthorizeAsync(User, dbRunbook, RunbookOperations.Delete);
        if (!authResult.Succeeded) return Forbid();

        _context.Runbooks.Remove(dbRunbook);
        await _context.SaveChangesAsync();

        return Ok();
    }

    [AllowAnonymous]
    [SwaggerOperation(Summary = "Delete Runbook")]
    [HttpGet("{id}/path", Name = "RunbookPath")]
    public async Task<object> GetRunbookPath(int id) {
        return await _context.Runbooks.Ancestors(id);
    }

    [SwaggerOperation(Summary = "Move Runbook")]
    [HttpPost("{id}/move", Name = "RunbookMove")]
    public async Task<ActionResult<RunbookDto>> MoveRunbook(int id, [Required]RunbookMoveDto dto) {
        var dbRunbook = await _context.Runbooks.FindAsync(id);
        if (dbRunbook is null) return NotFound();

        var authResult = await _auth.AuthorizeAsync(User, dbRunbook, RunbookOperations.Delete);
        if (!authResult.Succeeded) return Forbid();

        var dbTarget = await _context.Runbooks.Where(r =>
            r.Id == dto.TargetId && r.WorkspaceId == dbRunbook.WorkspaceId && r.OrgId == dbRunbook.OrgId
        ).FirstOrDefaultAsync();
        if (dbTarget is null) return NotFound();

        await using var tx = await _context.Database.BeginTransactionAsync();

        var ancestors = await _context.Runbooks.Ancestors(dbTarget.Id);

        Console.WriteLine(ancestors.Dump());

        if (ancestors.Any(a => a.Id == dbRunbook.Id))
            return BadRequest("Cannot move to a child.");

        switch (dto.Operation) {
            case RunbookMoveOp.InsertInto:
                if (ancestors.Count > 2) BadRequest("Cannot move more than three levels deep.");
                dbRunbook.ParentId = dbTarget.Id;
                dbRunbook.RankContainerId = dbTarget.ItemContainerId;
                dbRunbook.Rank = await _context.NextRankAsync(_context.Runbooks, dbRunbook.RankContainerId);
                break;
            case RunbookMoveOp.InsertAfter:
                dbRunbook.ParentId = dbTarget.ParentId;
                dbRunbook.RankContainerId = dbTarget.RankContainerId;
                dbRunbook.Rank = await _context.RankAfterAsync(_context.Runbooks, dbTarget.RankContainerId, dbTarget);
                break;
            case RunbookMoveOp.InsertBefore:
                dbRunbook.ParentId = dbTarget.ParentId;
                dbRunbook.RankContainerId = dbTarget.RankContainerId;
                dbRunbook.Rank = await _context.RankBeforeAsync(_context.Runbooks, dbTarget.RankContainerId, dbTarget);
                break;
        }

        await _context.SaveChangesAsync();
        await tx.CommitAsync();

        return RunbookDto.FromEntity(dbRunbook);
    }

    [SwaggerOperation(Summary = "Publish Runbook")]
    [HttpPost("/api/v{apiVersion:apiVersion}/orgs/{org:int}/runbooks/{id}/publish", Name = "RunbookPublish")]
    public async Task<ActionResult<bool>> PublishRunbook(int org, int id) {
        var dbRunbook = await _context.Runbooks.FindAsync(id);
        if (dbRunbook is null) return NotFound();

        var authResult = await _auth.AuthorizeAsync(User, dbRunbook, RunbookOperations.Update);
        if (!authResult.Succeeded) return Forbid();

        // await using var tx = await _context.Database.BeginTransactionAsync();

        await _docs.Publish(dbRunbook.DocId);
        var doc = await _docs.GetPublishedDoc(dbRunbook.DocId);

        var schema = await _docs.GetSchemaAsync("v0");
        var node = NodeDto.FromJson(doc.Snapshot.DocJson);
        var docNode = Node.FromJSON(schema, node);

        var text = docNode.TextBetween(0, docNode.NodeSize - 2, "\n");

        var fts = new RunbookFts {
            Name = dbRunbook.Name,
            OrgId = dbRunbook.OrgId,
            RunbookId = dbRunbook.Id,
            DocString = text,
            WorkspaceId = dbRunbook.WorkspaceId,
        };
        Console.WriteLine(fts.Dump());

        await _context.RunbookFts.Upsert(fts).RunAsync();
        await _context.SaveChangesAsync();

        return true;
    }

    [SwaggerOperation(Summary = "Search Runbooks")]
    [HttpGet("/api/v{apiVersion:apiVersion}/orgs/{org:int}/runbooks/search", Name = "RunbookSearch")]
    public async Task<ActionResult<List<RunbookFtsDto>>> SearchRunbook(int org, [Required, FromQuery]string search) {
        var authResult = await _auth.AuthorizeAsync(User, org, RunbookOperations.List);

        if (string.IsNullOrEmpty(search)) return new List<RunbookFtsDto>();

        var results = await (
            from r in _context.RunbookFts
            let QUERY = EF.Functions.ToTsQuery( ((string)(object)EF.Functions.WebSearchToTsQuery("english", search)) + ":*")
            where r.OrgId == org && r.SearchVector.Matches(QUERY)
            select new RunbookFtsDto {
                Name = r.Name,
                RunbookId = r.RunbookId,
                Text = QUERY.GetResultHeadline(r.DocString),
            }).Take(10).ToListAsync();

        return results;
    }

    private bool RunbookExists(int id) {
        return _context.Runbooks.Any(e => e.Id == id);
    }

}
