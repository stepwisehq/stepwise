using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StepWise.Authorization;
using StepWise.Data.Models;
using StepWise.Dto;

namespace StepWise.Controllers;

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
}