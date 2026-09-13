using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Swashbuckle.AspNetCore.Annotations;

using StepWise.Authorization;
using StepWise.Data.Models;
using StepWise.Dto;


namespace StepWise.Server.Controllers;

[Route("api/v{apiVersion:apiVersion}/[controller]")]
[ApiController]
public class WorkspacesController : ControllerBase {
    private readonly StepWiseDbContext _context;
    private readonly ILogger<WorkspacesController> _logger;
    private readonly IAuthorizationService _authorizationService;

    public WorkspacesController(ILogger<WorkspacesController> logger, StepWiseDbContext context, IAuthorizationService authorizationService) {
        _context = context;
        _logger = logger;
        _authorizationService = authorizationService;
    }

    [Tags("Workspaces", "Orgs")]
    [SwaggerOperation(Summary = "List Workspaces by Org")]
    [HttpGet("/api/v{apiVersion:apiVersion}/orgs/{org:int}/[controller]", Name = "WorkspaceList")]
    public async Task<ActionResult<IEnumerable<WorkspaceDto>>> GetWorkspaceByOrg(int org) {
        var authResult = await _authorizationService.AuthorizeAsync(User, org, WorkspaceOperations.List);
        if (!authResult.Succeeded) return Forbid();

        return (await _context.Workspaces
            .Where(w => w.OrgId == org)
            .ToListAsync())
            .Select(w => new WorkspaceDto {
                Id = w.Id,
                OrgId = w.OrgId,
                Name = w.Name,
            }).ToList();
    }

    [SwaggerOperation(Summary = "Get Workspace by Id")]
    [HttpGet("{workspaceId:int}", Name = "WorkspaceGet")]
    public async Task<ActionResult<WorkspaceDto>> GetWorkspaceById(int workspaceId) {
        var workspace = await _context.Workspaces.FindAsync(workspaceId);
        if (workspace == null) return NotFound();

        var authResult = await _authorizationService.AuthorizeAsync(User, workspace, WorkspaceOperations.Read);
        if (!authResult.Succeeded) return Forbid();

        var dto = new WorkspaceDto {
            Id = workspace.Id,
            OrgId = workspace.OrgId,
            Name = workspace.Name,
        };

        return dto;
    }

    [Tags("Workspaces", "Orgs")]
    [SwaggerOperation(Summary = "Create Workspace in Org")]
    [HttpPost("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/[controller]", Name = "WorkspaceCreate")]
    [ProducesResponseType(typeof(WorkspaceDto), 201)]
    public async Task<ActionResult<WorkspaceDto>> PostWorkspace(int orgId, [Required]WorkspaceCreateDto dto) {
        var authResult = await _authorizationService.AuthorizeAsync(User, orgId, WorkspaceOperations.Create);
        if (!authResult.Succeeded) return Forbid();

        var workspace = new Workspace {
            Name = dto.Name,
            Key = dto.Name,
            OrgId = orgId,
            RunbookContainer = new ItemContainer(),
        };
        _context.Workspaces.Add(workspace);
        await _context.SaveChangesAsync();

        return CreatedAtAction("GetWorkspaceById", new { id = workspace.Id, }, workspace);
    }

    [SwaggerOperation(Summary = "Update Workspace by Id")]
    [HttpPut("{workspaceId:int}", Name = "WorkspaceUpdate")]
    public async Task<IActionResult> PutWorkspace(int workspaceId, WorkspaceCreateDto dto) {
        var dbWorkspace = await _context.Workspaces.FindAsync(workspaceId);
        if (dbWorkspace == null) return NotFound();

        var authResult = await _authorizationService.AuthorizeAsync(User, dbWorkspace, WorkspaceOperations.Update);
        if (!authResult.Succeeded) return Forbid();

        dbWorkspace.Name = dto.Name;

        await _context.SaveChangesAsync();

        return NoContent();
    }
}