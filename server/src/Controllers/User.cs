using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.Services.Storage;
using LinqToDB;

namespace StepWise.Controllers;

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

    [AllowAnonymous]
    [HttpPost("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/users", Name = "UserList")]
    public async Task<ActionResult<List<UserDto>>> ListOrgUsers(int orgId, [FromQuery]string? query) {
        var dbUsers = await _db.Users.Where(u => u.OrgId == orgId && u.Email!.StartsWith(query)).ToListAsync();
        return dbUsers.Select(u => UserDto.FromEntity(u)).ToList();
    }
}