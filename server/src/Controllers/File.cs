using System.ComponentModel.DataAnnotations;
using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using Npgsql;
using Npgsql.EntityFrameworkCore;

using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.OpenApi;
using StepWise.Services.Storage;

namespace StepWise.Controllers;

[Route("api/[controller]")]
[ApiController]
public class FilesController : ControllerBase {
    private readonly ILogger<OrgsController> _logger;
    private readonly StepWiseDbContext _db;
    UserManager<ApplicationUser> _userManager;
    private readonly BlobStorage _blobStor;
    private readonly HttpContextLinkGenerator _linkGen;

    public FilesController(
        ILogger<OrgsController> logger,
        StepWiseDbContext db,
        UserManager<ApplicationUser> userManager,
        BlobStorage blobStor,
        HttpContextLinkGenerator linkGen) {
        _logger = logger;
        _db = db;
        _userManager = userManager;
        _blobStor = blobStor;
        _linkGen = linkGen;
    }

    [AllowAnonymous]
    [BinaryContent]
    [HttpGet("/f/{id}", Name="FileGet")]
    public async Task<ActionResult> GetFile([FromRoute]Guid id) {
        var userId = _userManager.GetUserId(User);

        if (id == Guid.Empty) return BadRequest();

        var link = _linkGen.GetUriByAction(
            action: nameof(GetFile),
            values: new {id = "foo"}
        );

        Console.WriteLine(link);

        var blob = await _db.Files.FindAsync(id);

        if (blob == null) return NotFound();

        Response.Headers["Content-Type"] = blob.MediaType;
        Response.Headers["Content-Length"] = blob.Length.ToString();
        Response.StatusCode = StatusCodes.Status200OK;

        var res = await _blobStor.WriteBlobToStream(id, Response.Body);

        if (res == StatusCodes.Status404NotFound) return NotFound();
        if (res == StatusCodes.Status200OK) return Empty;

        // var blobInfo = await _db.Files.FindAsync(id);

        // if (blobInfo == null) return NotFound();

        // Response.Headers["Content-Type"] = "image/png";

        // var npg = (NpgsqlConnection)_db.Database.GetDbConnection();
        // if (npg.State != ConnectionState.Open) await npg.OpenAsync();
        // var loManager = new NpgsqlLargeObjectManager(npg);

        // await using var tx = await npg.BeginTransactionAsync();
        // using var stream = await loManager.OpenReadWriteAsync(blobInfo.LargeObject);

        // await stream.CopyToAsync(Response.Body);


        // var npg = (NpgsqlConnection)_db.Database.GetDbConnection();
        // Console.WriteLine(npg);

        // var connection = _db.Database.GetDbConnection();
        // await connection.OpenAsync();
        // var command = connection.CreateCommand();

        // command.CommandText = "SELECT content FROM files WHERE id = @id";
        // command.Parameters.Add(new NpgsqlParameter {
        //     ParameterName = "@id",
        //     Value = id,
        //     DbType = DbType.Guid
        // });

        // var res = await command.ExecuteReaderAsync();

        // Console.WriteLine($"Has rows {res.HasRows}");
        // await res.ReadAsync();
        // if (!res.HasRows) return NotFound();

        // var stream = res.GetStream(0);
        // await stream.CopyToAsync(Response.Body);

        return Empty;
    }

    [AllowAnonymous]
    [BinaryContent]
    [HttpPost("/api/orgs/{org:int}/[controller]", Name="FileCreateInOrg")]
    public async Task<ActionResult<FileInfoDto>> PostFile(
        [FromRoute]int org,
        [FromHeader(Name="x-sw-filename")]string fileName,
        [FromHeader(Name="Content-Length")][Required]int contentLength,
        [FromHeader(Name="Content-Type")][Required]string contentType)
    {
        var npg = (NpgsqlConnection)_db.Database.GetDbConnection();
        if (npg.State != ConnectionState.Open) await npg.OpenAsync();

        await using var tx = await npg.BeginTransactionAsync();

        var fileId = Guid.NewGuid();

        var file = new Blob() {
            Id = fileId,
            OrgId = org,
            MediaType = contentType,
            FileName = fileName,
            Length = contentLength
        };
        await _db.AddAsync(file);
        await _db.SaveChangesAsync();

        await _blobStor.CreateFromStream(fileId, Request.Body);

        await tx.CommitAsync();

        // var connection = _db.Database.GetDbConnection();
        // await connection.OpenAsync();
        // var command = connection.CreateCommand();

        // command.CommandText = "INSERT INTO files VALUES(@id, @content) RETURNING id";
        // command.Parameters.Add(new NpgsqlParameter {
        //     ParameterName = "@id",
        //     Value = Guid.NewGuid(),
        //     DbType = DbType.Guid
        // });

        // command.Parameters.Add(new NpgsqlParameter {
        //     ParameterName = "@content",
        //     Value = Request.Body,
        //     DbType = DbType.Binary,
        //     Size = contentLength,
        // });

        // var res = await command.ExecuteScalarAsync();

        // if (res == null) return BadRequest();

        var dto = new FileInfoDto {
            Id = file.Id,
            MediaType = file.MediaType
        };

        return Ok(dto);
    }
}