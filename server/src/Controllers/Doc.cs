using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;


using StepWise.Authorization;
using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.Hubs;
using StepWise.OpenApi;
using StepWise.Services;
using StepWise.Services.Storage;


namespace StepWise.Server.Controllers;

[Route("api/v{apiVersion:apiVersion}/[controller]")]
[ApiController]
public class DocsController : ControllerBase {
    private readonly IOrgAccessor _org;
    private readonly ILogger<OrgsController> _logger;
    private readonly DocService _docs;
    private readonly FileSystem _fileSystem;
    private readonly HttpContextLinkGenerator _linkGen;
    private readonly StepWiseDbContext _db;
    private readonly UserManager<ApplicationUser> _userM;
    private readonly IAuthorizationService _auth;

    public DocsController (
        IOrgAccessor org,
        DocService docs,
        StepWiseDbContext db,
        UserManager<ApplicationUser> userManager,
        IAuthorizationService authorizationService,
        ILogger<OrgsController> logger,
        FileSystem fileSystem,
        HttpContextLinkGenerator linkGen)
    {
        _org = org;
        _docs = docs;
        _db = db;
        _userM = userManager;
        _auth = authorizationService;
        _logger = logger;
        _fileSystem = fileSystem;
        _linkGen = linkGen;
    }

    [HttpPost("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/docs/{docId:Guid}/publication", Name="DocPublish")]
    public async Task<ActionResult<bool>> Publish(
        [FromRoute][Required]Guid docId,
        [FromRoute][Required]int orgId)
    {
        var authRes = await _auth.AuthorizeAsync(User,  new OrgKey(orgId), DocOperations.Update);
        if (!authRes.Succeeded) return Forbid();

        await _docs.Publish2(docId);

        return true;
    }

    [HttpGet("/api/v{apiVersion:apiVersion}/docs/{docId:Guid}/material", Name="DocMaterialGet")]
    public async Task<ActionResult<DocMaterialDto>> GetDocMaterial([Required]Guid docId, [FromQuery]int? version) {
        var authRes = await _auth.AuthorizeAsync(User, new OrgKey(_org.Id), DocOperations.Read);
        if (!authRes.Succeeded) return Forbid();

        var doc = await _docs.GetDoc(docId, version ?? 0, true);
        return DocMaterialDto.FromEntity(doc);
    }

    [FileUpload]
    [HttpPost("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/docs/{docId:Guid}/attachments", Name="DocAttachmentCreate")]
    public async Task<ActionResult<FileInfoDto>> CreateAttachment(
        [FromRoute][Required]int orgId,
        [FromRoute][Required]Guid docId,
        [FromHeader][Required]FileCreateDto dto)
    {
        var authRes = await _auth.AuthorizeAsync(User, new OrgKey(orgId), DocOperations.Update);
        if (!authRes.Succeeded) return Forbid();

        var userId = _userM.GetUserId(User);
        if (userId is null) return Unauthorized();

        await using var tx = await _db.Database.BeginTransactionAsync();

        var doc = await _db.Docs.FindAsync(docId);
        if (doc is null) return BadRequest();

        var name = $"{docId}/{dto.Name}";

        var file = await _fileSystem.SaveAsync(new() {
            OrgId = orgId,
            ContainerName = "doc-attachments",
            Size = dto.ContentLength,
            MediaType = dto.MediaType,
            Name = dto.Name,
        }, Request.BodyReader);
        if (file is null) return BadRequest();

        doc.Attachments.Add(new() {
            Id = Guid.NewGuid(),
            OrgId = file.OrgId,
            AuthorId = Guid.Parse(userId),
            FileId = file.Id,
            DocId = doc.Id,
            File = file,
        });
        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        var link = _linkGen.GetUriByAction(
            controller: "Files",
            action: nameof(FilesController.GetFile),
            values: new { orgId, fileId = file.Id}
        );

        if (link == null) return BadRequest();

        return Ok(new FileInfoDto {
            Id = file.Id,
            MediaType = file.MediaType,
            Name = file.Name,
            Size = file.Size,
            Url = link.ToString(),
        });
    }
}