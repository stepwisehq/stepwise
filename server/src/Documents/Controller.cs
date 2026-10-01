using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;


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

        var doc = await FindAuthorizedDocument(orgId, docId, DocOperations.Update);
        if (doc is null) return NotFound();

        if (await _db.Pages.AnyAsync(page => page.DocId == doc.Id))
            return BadRequest("Pages must be published through the page publication endpoint.");

        await _docs.Publish(doc.Id);

        return true;
    }

    [HttpGet("/api/v{apiVersion:apiVersion}/docs/{docId:Guid}/material", Name="DocMaterialGet")]
    public async Task<ActionResult<DocMaterialDto>> GetDocMaterial([Required]Guid docId, [FromQuery]int? version) {
        var authRes = await _auth.AuthorizeAsync(User, new OrgKey(_org.Id), DocOperations.Read);
        if (!authRes.Succeeded) return Forbid();

        var authorizedDoc = await FindAuthorizedDocument(_org.Id, docId, DocOperations.Read);
        if (authorizedDoc is null) return NotFound();

        var doc = version is int exactVersion
            ? await _docs.GetDoc(authorizedDoc.Id, exactVersion)
            : await _docs.GetLatestDoc(authorizedDoc.Id);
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

        var doc = await FindAuthorizedDocument(orgId, docId, DocOperations.Update);
        if (doc is null) return NotFound();

        var userId = _userM.GetUserId(User);
        if (userId is null) return Unauthorized();

        await using var tx = await _db.Database.BeginTransactionAsync();

        var file = await _fileSystem.SaveAsync(new() {
            OrgId = doc.OrgId,
            ContainerName = "doc-attachments",
            Size = dto.ContentLength,
            MediaType = dto.MediaType,
            Name = dto.Name,
        }, Request.BodyReader);
        if (file is null) return BadRequest();

        doc.Attachments.Add(new() {
            Id = Guid.NewGuid(),
            OrgId = doc.OrgId,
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
            values: new { orgId = doc.OrgId, fileId = file.Id}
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

    private async Task<Doc?> FindAuthorizedDocument(
        int orgId,
        Guid docId,
        DocOperationRequirement operation)
    {
        var doc = await _db.Docs.FindAsync(docId);
        if (doc is null || doc.OrgId != orgId) return null;

        var authResult = await _auth.AuthorizeAsync(User, doc, operation);
        return authResult.Succeeded ? doc : null;
    }
}
