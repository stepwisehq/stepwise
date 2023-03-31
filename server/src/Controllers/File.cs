using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;


using StepWise.Authorization;
using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.OpenApi;
using StepWise.Services.Storage;

namespace StepWise.Controllers;

[Route("api/[controller]")]
[ApiController]
public class FilesController : ControllerBase {
    private readonly ILogger<OrgsController> _logger;
    private readonly FileSystem _fileSystem;
    private readonly HttpContextLinkGenerator _linkGen;
    private readonly StepWiseDbContext _db;
    private readonly UserManager<ApplicationUser> _userM;
    private readonly IAuthorizationService _auth;

    public FilesController (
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
    [BinaryContent]
    [HttpGet("/f/{id}", Name="FileGet")]
    public async Task<ActionResult> GetFile([FromRoute]Guid id) {
        if (id == Guid.Empty) return BadRequest();
        var blob = await _db.Files.FindAsync(id);
        if (blob == null) return NotFound();

        Response.Headers["Content-Type"] = blob.MediaType;
        Response.Headers["Content-Length"] = blob.Length.ToString();
        Response.StatusCode = StatusCodes.Status200OK;

        var res = await _fileSystem.ReadAsync(id, Response.Body);
        if (res == StatusCodes.Status404NotFound) return NotFound();
        if (res == StatusCodes.Status200OK) return Empty;

        return Empty;
    }

    [BinaryContent]
    [HttpPost("/api/orgs/{org:int}/[controller]", Name="FileCreateInOrg")]
    public async Task<ActionResult<FileInfoDto>> PostFile(
        [FromRoute]int org,
        [FromHeader(Name="x-sw-filename")]string fileName,
        [FromHeader(Name="Content-Length")][Required]int contentLength,
        [FromHeader(Name="Content-Type")][Required]string contentType)
    {
        var authRes = await _auth.AuthorizeAsync(User, org, FileOperations.Create);

        if (!authRes.Succeeded) return Forbid();

        var fileReq = new CreateFileRequest() {
            OrgId = org,
            MediaType = contentType,
            FileName = fileName,
            Length = contentLength
        };

        var file = await _fileSystem.SaveAsync(fileReq, Request.Body);

        var link = _linkGen.GetUriByAction(
            action: nameof(GetFile),
            values: new {id = file.Id}
        );

        if (link == null) return BadRequest();

        var dto = new FileInfoDto {
            Id = file.Id,
            MediaType = file.MediaType,
            Url = link
        };

        return Ok(dto);
    }
}