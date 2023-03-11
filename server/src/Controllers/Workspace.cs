using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;
using Swashbuckle.AspNetCore.Annotations;

using StepWise.Data.Models;
using StepWise.Dto;
namespace StepWise.Controllers;

[Route("api/[controller]")]
[ApiController]
public class WorkspacesController : ControllerBase {
    private readonly StepWiseDbContext _context;
    private readonly ILogger<WorkspacesController> _logger;

    public WorkspacesController(ILogger<WorkspacesController> logger, StepWiseDbContext context) {
        _context = context;
        _logger = logger;
    }

    [Tags("Workspaces", "Orgs")]
    [SwaggerOperation(Summary = "List Workspaces by Org")]
    [HttpGet("/api/orgs/{org:int}/[controller]", Name = "WorkspaceList")]
    public async Task<ActionResult<IEnumerable<WorkspaceDto>>> GetWorkspaceByOrg(int org) =>
        (await _context.Workspaces
            .Where(w => w.OrgId == org)
            .ToListAsync())
            .Select(w => new WorkspaceDto {
                Id = w.Id,
                OrgId = w.OrgId,
                Name = w.Name,
            }).ToList();

    [SwaggerOperation(Summary = "Get Workspace by Id")]
    [HttpGet("{id:int}", Name = "WorkspaceGet")]
    public async Task<ActionResult<WorkspaceDto>> GetWorkspaceById(int id) {
        var workspace = await _context.Workspaces.FindAsync(id);

        if (workspace == null)
            return NotFound();

        var dto = new WorkspaceDto {
            Id = workspace.Id,
            OrgId = workspace.OrgId,
            Name = workspace.Name,
        };

        return dto;
    }

    [Tags("Workspaces", "Orgs")]
    [SwaggerOperation(Summary = "Create Workspace in Org")]
    [HttpPost("/api/orgs/{org:int}/[controller]", Name = "WorkspaceCreate")]
    [ProducesResponseType(typeof(WorkspaceDto), 201)]
    public async Task<ActionResult<WorkspaceDto>> PostWorkspace(int org, WorkspaceCreateDto dto) {
        var workspace = new Workspace {
            Name = dto.Name,
            OrgId = org
        };
        _context.Workspaces.Add(workspace);
        await _context.SaveChangesAsync();

        return CreatedAtAction("GetWorkspaceById", new { id = workspace.Id, }, workspace);
    }

    [SwaggerOperation(Summary = "Update Workspace by Id")]
    [HttpPut("{id}", Name = "WorkspaceUpdate")]
    public async Task<IActionResult> PutWorkspace(int id, WorkspaceCreateDto dto) {
        var dbWorkspace = await _context.Workspaces.FindAsync(id);
        if (dbWorkspace == null)
            return NotFound();

        dbWorkspace.Name = dto.Name;

        await _context.SaveChangesAsync();

        return NoContent();
    }
}