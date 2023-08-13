using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using StepWise.Data.Models;
using StepWise.Dto;

namespace StepWise.Controllers;

[Route("api/v{apiVersion:apiVersion}/[controller]")]
[ApiController]
public class OrgsController : ControllerBase {
    private readonly StepWiseDbContext _db;
    private readonly ILogger<OrgsController> _logger;

    public OrgsController(
        StepWiseDbContext db,
        ILogger<OrgsController> logger)
    {
        _db = db;
        _logger = logger;
    }

    [HttpGet("{id}", Name = "OrgGetById")]
    public async Task<ActionResult<OrgDto>> GetOrgById([Required]int id) {
        var org = await _db.Orgs.FindAsync(id);

        if (org is null) return NotFound();

        return Ok(OrgDto.FromEntity(org));
    }
}