using System.ComponentModel.DataAnnotations;
using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using Npgsql;
using Npgsql.EntityFrameworkCore;

using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.OpenApi;

namespace StepWise.Controllers;

[Route("api/[controller]")]
[ApiController]
public class FilesController : ControllerBase {
    private readonly ILogger<OrgsController> _logger;
    private readonly StepWiseDbContext _db;

    public FilesController(
        ILogger<OrgsController> logger,
        StepWiseDbContext db) {
        _logger = logger;
        _db = db;
    }

    [AllowAnonymous]
    [BinaryContent]
    [HttpGet("/f/{id}", Name="FileGet")]
    public async Task<ActionResult> GetFile([FromRoute]Guid id) {
        if (id == Guid.Empty) return BadRequest();

        Console.WriteLine($"Getting file with id {id}");

        var blobInfo = await _db.Files.FindAsync(id);

        if (blobInfo == null) return NotFound();

        var npg = (NpgsqlConnection)_db.Database.GetDbConnection();
        if (npg.State != ConnectionState.Open) await npg.OpenAsync();
        var loManager = new NpgsqlLargeObjectManager(npg);

        await using var tx = await npg.BeginTransactionAsync();
        using var stream = await loManager.OpenReadWriteAsync(blobInfo.LargeObject);

        await stream.CopyToAsync(Response.Body);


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

        return Ok();
    }

    [AllowAnonymous]
    [BinaryContent]
    [HttpPost(Name="FileCreate")]
    public async Task<ActionResult<FileInfoDto>> PostFile(
        [FromHeader(Name="x-sw-filename")]string fileName,
        [FromHeader(Name="Content-Length")][Required]int contentLength)
    {
        var npg = (NpgsqlConnection)_db.Database.GetDbConnection();
        if (npg.State != ConnectionState.Open) await npg.OpenAsync();
        var loManager = new NpgsqlLargeObjectManager(npg);

        await using var tx = await npg.BeginTransactionAsync();

        var oid = await loManager.CreateAsync(0u);
        Console.WriteLine(oid);

        var file = new Blob() {
            Id = Guid.NewGuid(),
            LargeObject = oid
        };

        await _db.AddAsync(file);
        await _db.SaveChangesAsync();

        await using var stream = await loManager.OpenReadWriteAsync(oid);

        await Request.Body.CopyToAsync(stream);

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
        };

        return Ok(dto);
    }
}