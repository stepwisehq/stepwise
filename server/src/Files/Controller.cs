using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

using StepWise.Authorization;
using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.OpenApi;
using StepWise.Services.Storage;


namespace StepWise.Server.Controllers;

[Route("api/v{apiVersion:apiVersion}/[controller]")]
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

    [ApiExplorerSettings(IgnoreApi = true)]
    [HttpGet("/f/{orgId:int}/{fileId:Guid}", Name="FileGet")]
    public async Task<ActionResult> GetFile(int orgId, [FromRoute]Guid fileId) {
        if (fileId == Guid.Empty) return BadRequest();

        var orgAuth = await _auth.AuthorizeAsync(User, new OrgKey(orgId), OrgOperations.Read);
        if (!orgAuth.Succeeded) return Forbid();

        var blob = await _db.Files.FindAsync(fileId);
        if (blob is null || blob.OrgId != orgId) return NotFound();

        var fileAuth = await _auth.AuthorizeAsync(User, blob, FileOperations.Read);
        if (!fileAuth.Succeeded) return NotFound();

        Response.ContentType = blob.MediaType;
        Response.ContentLength = blob.Size;
        Response.StatusCode = StatusCodes.Status200OK;

        await Response.StartAsync();
        var res = await _fileSystem.ReadAsync(fileId, Response.BodyWriter);

        if (res == StatusCodes.Status404NotFound) return NotFound();
        if (res == StatusCodes.Status200OK) return Empty;

        return Empty;
    }

    [FileUpload]
    [HttpPost("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/[controller]", Name="FileCreateInOrg")]
    public async Task<ActionResult<FileInfoDto>> PostFile(
        [FromRoute]int orgId,
        [FromHeader]FileCreateDto dto)
    {
        var authRes = await _auth.AuthorizeAsync(User, new OrgKey(orgId), FileOperations.Create);
        if (!authRes.Succeeded) return Forbid();

        var fileReq = new CreateFileRequest() {
            OrgId = orgId,
            ContainerName = "default",
            MediaType = dto.MediaType,
            Name = dto.Name,
            Size = dto.ContentLength
        };

        var tx = await _db.Database.BeginTransactionAsync();
        var file = await _fileSystem.SaveAsync(fileReq, Request.BodyReader);
        await tx.CommitAsync();

        var link = _linkGen.GetUriByAction(
            controller: "Files",
            action: nameof(GetFile),
            values: new {orgId, fileId = file.Id}
        );

        if (link == null) return BadRequest();

        var res = new FileInfoDto {
            Id = file.Id,
            Name = file.Name,
            MediaType = file.MediaType,
            Size = file.Size,
            Url = link
        };

        return Ok(res);
    }
}
