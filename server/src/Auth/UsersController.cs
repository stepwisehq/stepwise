using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

using StepWise.Authorization;
using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.Services.Storage;
using Microsoft.EntityFrameworkCore;


namespace StepWise.Server.Controllers;

[Route("api/v{apiVersion:apiVersion}/[controller]")]
[ApiController]
public class UsersController : ControllerBase {
    private readonly ILogger<OrgsController> _logger;
    private readonly FileSystem _fileSystem;
    private readonly HttpContextLinkGenerator _linkGen;
    private readonly StepWiseDbContext _db;
    private readonly UserManager<ApplicationUser> _userM;
    private readonly IAuthorizationService _auth;

    public UsersController (
        StepWiseDbContext db,
        UserManager<ApplicationUser> userManager,
        IAuthorizationService authorizationService,
        ILogger<OrgsController> logger,
        FileSystem fileSystem,
        HttpContextLinkGenerator linkGen) {
        _db = db;
        _userM = userManager;
        _auth = authorizationService;
        _logger = logger;
        _fileSystem = fileSystem;
        _linkGen = linkGen;
    }

    [HttpPost("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/users", Name = "UserList")]
    public async Task<ActionResult<List<UserDto>>> ListOrgUsers(int orgId, [FromQuery]string? query) {
        var authResult = await _auth.AuthorizeAsync(User, new OrgKey(orgId), OrgOperations.Read);
        if (!authResult.Succeeded) return Forbid();

        if (string.IsNullOrEmpty(query)) return new List<UserDto>();

        var dbUsers = await _db.Users
            .Include(u => u.OrgMemberships)
            .Where(u => u.OrgMemberships.Any(om => om.OrgId == orgId) && u.Email!.StartsWith(query)).ToListAsync();
        return dbUsers.Select(u => UserDto.FromEntity(u)).ToList();
    }

    [HttpPost("/api/v{apiVersion:apiVersion}/user/orgs", Name = "UserOrgList")]
    public async Task<ActionResult<List<OrgDto>>> ListUserOrgs(int orgId, [FromQuery]string? query) {
        var userId = User.GetId();
        var dbUser = await _db.Users.Where(u => u.Id == userId).Include(u => u.Orgs).SingleAsync();
        return dbUser.Orgs.Select(o => OrgDto.FromEntity(o)).ToList();
    }
}