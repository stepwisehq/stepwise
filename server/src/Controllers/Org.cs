using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StepWise.Authorization;
using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.Orchestration;

namespace StepWise.Server.Controllers;

[Route("api/v{apiVersion:apiVersion}/[controller]")]
[ApiController]
public class OrgsController : ControllerBase {
    private readonly StepWiseDbContext _db;
    private readonly ILogger<OrgsController> _logger;
    private readonly IAuthorizationService _auth;

    public OrgsController(
        StepWiseDbContext db,
        IAuthorizationService authorizationService,
        ILogger<OrgsController> logger)
    {
        _db = db;
        _auth = authorizationService;
        _logger = logger;
    }

    [HttpGet("{orgId}", Name = "OrgGetById")]
    public async Task<ActionResult<OrgDto>> GetOrgById([Required]int orgId) {
        var authResult = await _auth.AuthorizeAsync(User, new OrgKey(orgId), OrgOperations.Read);
        if (!authResult.Succeeded) return Forbid();

        var org = await _db.Orgs.FindAsync(orgId);

        if (org is null) return NotFound();

        return Ok(OrgDto.FromEntity(org));
    }

    [HttpGet("{orgId}/status", Name = "OrgGetStatus")]
    public async Task<ActionResult<OrgStatusDto>> GetStatus([Required]int orgId) {
        var authResult = await _auth.AuthorizeAsync(User, new OrgKey(orgId), OrgOperations.Read);
        if (!authResult.Succeeded) return Forbid();

        var promptCount = await _db.RunSteps.Where(s => s.OrgId == orgId && s.Status == StepStatus.Running && s.Type == StepType.Input).CountAsync();
        var runningExecutionCount = await _db.Runs.Where(s => s.OrgId == orgId &&  s.Status == RunStatus.Running).CountAsync();
        var completedExecutions = await _db.Runs.Where(s => s.OrgId == orgId &&  s.FinishedAt != null).Select(s => new { s.Status }).ToListAsync();

        var failedCount = completedExecutions.Where(e => e.Status == RunStatus.Failed).Count();
        var succeededCount = completedExecutions.Where(e => e.Status == RunStatus.Succeeded).Count();

        return Ok(new OrgStatusDto {
            CompletedExecutions = completedExecutions.Count(),
            RunningExecutions = runningExecutionCount,
            PendingPromps = promptCount,
        });
    }
}
