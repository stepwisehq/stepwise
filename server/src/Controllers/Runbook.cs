using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Swashbuckle.AspNetCore.Annotations;


using StepWise.Data.Models;
using StepWise.Dto;

namespace StepWise.Controllers;

[Route("api/[controller]")]
[ApiController]
public class RunbooksController : ControllerBase {
    private readonly StepWiseDbContext _context;

    public RunbooksController(StepWiseDbContext context) {
        _context = context;
    }

    [SwaggerOperation(Summary = "List Runbooks by Org")]
    [HttpGet("/api/orgs/{org:int}/runbooks", Name = "RunbookListByOrg")]
    public async Task<ActionResult<IEnumerable<RunbookDto>>> GetRunbookByOrg(int org) {

        Console.WriteLine(ObjectDumper.Dump(User));
        Console.WriteLine(User.Identity.Dump());

        return (await _context.Runbooks.Where(r => r.OrgId == org).ToListAsync()).Select(r => new RunbookDto {
            Id = r.Id,
            OrgId = r.OrgId,
            WorkspaceId = r.WorkspaceId,
            Name = r.Name,
            DocId = r.DocId
        }).ToList();
    }

    [SwaggerOperation(Summary = "List Runbooks by Org and Workspace")]
    [HttpGet("/api/orgs/{org:int}/{workspace:int}/runbooks", Name = "RunbookListByOrgAndWorkspace")]
    public async Task<ActionResult<IEnumerable<RunbookDto>>> GetRunbookByOrgAndWorkspace(int org, int workspace) =>
        (await _context.Runbooks
            .Where(
                r => r.OrgId == org
                && r.WorkspaceId == workspace)
            .ToListAsync())
            .Select(r => new RunbookDto {
                Id = r.Id,
                OrgId = r.OrgId,
                WorkspaceId = r.WorkspaceId,
                Name = r.Name,
                DocId = r.DocId
            }).ToList();

    [SwaggerOperation(Summary = "Get Runbook by Id")]
    [HttpGet("{id}", Name = "RunbookGet")]
    public async Task<ActionResult<RunbookDto>> GetRunbook(int id) {
        var runbook = await _context.Runbooks.FindAsync(id);

        if (runbook == null)
            return NotFound();

        var dto = new RunbookDto {
            Id = runbook.Id,
            OrgId = runbook.OrgId,
            WorkspaceId = runbook.WorkspaceId,
            Name = runbook.Name,
            DocId = runbook.DocId
        };

        return dto;
    }

    [SwaggerOperation(Summary = "Update Runbook")]
    [HttpPut("{id}", Name = "RunbookUpdate")]
    public async Task<IActionResult> PutRunbook(int id, RunbookCreateDto dto) {
        var dbRunbook = await _context.Runbooks.FindAsync(id);
        if (dbRunbook == null)
            return NotFound();

        dbRunbook.Name = dto.Name;

        try {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException) {
            if (!RunbookExists(id))
                return NotFound();
            else
                throw;
        }

        return NoContent();
    }

    [Tags("Runbooks", "Orgs")]
    [SwaggerOperation(Summary = "Create Runbook in Org and Workspace")]
    [HttpPost("/api/orgs/{org:int}/{workspace:int}/[controller]", Name = "RunbookCreate")]
    [ProducesResponseType(typeof(RunbookDto), 201)]
    public async Task<ActionResult<RunbookDto>> PostRunbook(int org, int workspace, RunbookCreateDto dto) {
        var runbook = new Runbook {
            Id = 0,
            OrgId = org,
            WorkspaceId = workspace,
            Name = dto.Name
        };

        _context.Runbooks.Add(runbook);
        await _context.SaveChangesAsync();

        return CreatedAtAction("GetRunbook", new { id = runbook.Id}, runbook);
    }

    [SwaggerOperation(Summary = "Delete Runbook")]
    [HttpDelete("{id}", Name = "RunbookDelete")]
    public async Task<IActionResult> DeleteRunbook(int id) {
        var runbook = await _context.Runbooks.FindAsync(id);
        if (runbook == null)
            return NotFound();

        _context.Runbooks.Remove(runbook);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    private bool RunbookExists(int id) {
        return _context.Runbooks.Any(e => e.Id == id);
    }
}

