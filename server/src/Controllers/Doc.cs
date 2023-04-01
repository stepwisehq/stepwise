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
public class DocsController : ControllerBase {
    private readonly ILogger<OrgsController> _logger;
    private readonly FileSystem _fileSystem;
    private readonly HttpContextLinkGenerator _linkGen;
    private readonly StepWiseDbContext _db;
    private readonly UserManager<ApplicationUser> _userM;
    private readonly IAuthorizationService _auth;

    public DocsController (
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


    [FileUpload]
    [HttpGet("/orgs/{org:int}/docs/{id:int}/attachments", Name="DocAttachmentCreate")]
    public async Task<ActionResult<FileInfoDto>> CreateAttachment(
        [FromRoute][Required]int id,
        [FromHeader]FileCreateDto dto)
    {
        var authRes = await _auth.AuthorizeAsync(User, dto.Org, DocOperations.Update);
        if (!authRes.Succeeded) return Forbid();

        var doc = await _db.Docs.FindAsync(id);
        if (doc is null) return BadRequest();

        var userId = _userM.GetUserId(User);
        if (userId is null) return Unauthorized();

        var tx = await _db.Database.BeginTransactionAsync();

        var file = await _fileSystem.SaveAsync(new() {
            OrgId = dto.Org,
            Length = dto.Length,
            MediaType = dto.MediaType,
            FileName = dto.FileName,
        }, Request.Body);
        if (file is null) return BadRequest();

        doc.Attachments.Add(new() {
            OrgId = file.OrgId,
            UserId = Guid.Parse(userId),
            FileId = file.Id,
            DocId = doc.Id,
            File = file,
        });

        await tx.CommitAsync();

        var link = _linkGen.GetUriByAction(
            controller: nameof(FilesController),
            action: nameof(FilesController.GetFile),
            values: new {id = file.Id}
        );

        if (link == null) return BadRequest();

        return Ok(new FileInfoDto {
            Id = file.Id,
            MediaType = file.MediaType,
            FileName = file.FileName,
            Url = link.ToString(),
        });
    }
}