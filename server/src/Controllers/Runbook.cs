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
using StepWise.Server.Orchestration;

namespace StepWise.Controllers;

[Route("api/[controller]")]
[ApiController]
public class RunbooksController : ControllerBase {
    private readonly StepWiseDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IAuthorizationService _auth;

    public RunbooksController(
        StepWiseDbContext context,
        UserManager<ApplicationUser> userManager,
        IAuthorizationService authorizationService) {
        _context = context;
        _userManager = userManager;
        _auth = authorizationService;
    }

    [SwaggerOperation(Summary = "List Runbooks by Org")]
    [HttpGet("/api/orgs/{org:int}/runbooks", Name = "RunbookListByOrg")]
    public async Task<ActionResult<IEnumerable<RunbookDto>>> GetRunbookByOrg(int org) {
        var authResult = await _auth.AuthorizeAsync(User, org, RunbookOperations.List);
        if (!authResult.Succeeded) return Forbid();

        return (await _context.Runbooks.Where(r => r.OrgId == org).ToListAsync()).Select(r => new RunbookDto {
            Id = r.Id,
            OrgId = r.OrgId,
            WorkspaceId = r.WorkspaceId,
            Name = r.Name,
            DocId = r.DocId,
            Workflow = new() { Id = r.WorkflowId, Revision = r.WorkflowRevision }
        }).ToList();
    }

    [SwaggerOperation(Summary = "List Runbooks by Org and Workspace")]
    [HttpGet("/api/orgs/{org:int}/{workspace:int}/runbooks", Name = "RunbookListByOrgAndWorkspace")]
    public async Task<ActionResult<IEnumerable<RunbookDto>>> GetRunbookByOrgAndWorkspace(int org, int workspace) {
        var authResult = await _auth.AuthorizeAsync(User, org, RunbookOperations.List);
        if (!authResult.Succeeded) return Forbid();

        return (await _context.Runbooks
            .Where(
                r => r.OrgId == org
                && r.WorkspaceId == workspace)
            .ToListAsync())
            .Select(r => new RunbookDto {
                Id = r.Id,
                OrgId = r.OrgId,
                WorkspaceId = r.WorkspaceId,
                Name = r.Name,
                DocId = r.DocId,
                Workflow = new() { Id = r.WorkflowId, Revision = r.WorkflowRevision }
            }).ToList();
    }

    [SwaggerOperation(Summary = "Get Runbook by Id")]
    [HttpGet("{id}", Name = "RunbookGet")]
    public async Task<ActionResult<RunbookDto>> GetRunbook(int id) {
        var runbook = await _context.Runbooks.FindAsync(id);
        if (runbook == null) return NotFound();

        var authResult = await _auth.AuthorizeAsync(User, runbook, RunbookOperations.Read);
        if (!authResult.Succeeded) return Forbid();

        var dto = new RunbookDto {
            Id = runbook.Id,
            OrgId = runbook.OrgId,
            WorkspaceId = runbook.WorkspaceId,
            Name = runbook.Name,
            DocId = runbook.DocId,
            Workflow = new() { Id = runbook.WorkflowId, Revision = runbook.WorkflowRevision }
        };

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
    [HttpPost("/api/orgs/{org:int}/{workspace:int}/[controller]", Name = "RunbookCreate")]
    [ProducesResponseType(typeof(RunbookDto), 201)]
    public async Task<ActionResult<RunbookDto>> PostRunbook(int org, int workspace, [Required]RunbookCreateDto dto) {
        var authResult = await _auth.AuthorizeAsync(User, org, RunbookOperations.Create);
        if (!authResult.Succeeded) return Forbid();

        var dbOrg = await _context.Orgs.FindAsync(org);
        if (dbOrg is null) return  NotFound("Org not found.");

        var dbWorkspace = await _context.Workspaces.Where(w => w.OrgId == org && w.Id == workspace).FirstOrDefaultAsync();
        dbWorkspace ??= await _context.Workspaces.Where(w => w.OrgId == org && w.IsDefault).FirstOrDefaultAsync();

        if (dbWorkspace is null) return NotFound("Workspace not found.");

        var userId = Guid.Parse(_userManager.GetUserId(User)!);

        await using var tx = await _context.Database.BeginTransactionAsync();

        var rank = await _context.NextRankAsync(_context.Runbooks, dbWorkspace.RunbookContainerId);

        var runbook = new Runbook {
            Id = 0,
            UserId = userId,
            OrgId = org,
            Workspace = dbWorkspace,
            Name = dto.Name,
            Rank = rank,
            RankContainerId = dbWorkspace.RunbookContainerId,
            Doc = new Doc {
                UserId = userId,
                OrgId = org,
                Workspace = dbWorkspace,
            },
            Workflow = new Workflow {
                OrgId = org,
                Name = dto.Name,
                Definition = new WorkflowDefinition {
                    StartAt = "Start",
                    States = new() {
                        ["Start"] = new PromptState() {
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

        return CreatedAtAction("GetRunbook", new { id = runbook.Id}, runbook);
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

    private bool RunbookExists(int id) {
        return _context.Runbooks.Any(e => e.Id == id);
    }
}
