using System.Data;
using System.IO.Pipelines;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;

using StepWise.Data.Models;


namespace StepWise.Services.Storage;

public class PgBlobStorage {
    private readonly ILogger<PgBlobStorage> _logger;
    private readonly StepWiseDbContext _db;


    public PgBlobStorage(
        ILogger<PgBlobStorage> logger,
        StepWiseDbContext db)
    {
        _logger = logger;
        _db = db;
    }

    public async Task<int> ReadAsync(Guid id, PipeWriter pWriter) {
        var blobInfo = await _db.LargeObjects.FindAsync(id);

        if (blobInfo == null) return StatusCodes.Status404NotFound;

        var npg = (NpgsqlConnection)_db.Database.GetDbConnection();
        if (npg.State != ConnectionState.Open) await npg.OpenAsync();
        var loManager = new NpgsqlLargeObjectManager(npg);

        await using var tx = await npg.BeginTransactionAsync();
        var blobSource = await loManager.OpenReadWriteAsync(blobInfo.Loid);
        var pReader = PipeReader.Create(blobSource, new StreamPipeReaderOptions(bufferSize: 8192, minimumReadSize: 8192));
        await pReader.CopyToAsync(pWriter);
        return StatusCodes.Status200OK;
    }

    public async Task<int> SaveAsync(Guid fileId, PipeReader pReader) {
        var npg = (NpgsqlConnection)_db.Database.GetDbConnection();
        if (npg.State != ConnectionState.Open) await npg.OpenAsync();
        var loManager = new NpgsqlLargeObjectManager(npg);

        var oid = await loManager.CreateAsync(0u);

        var lo = new LargeObjectBlob {
            Id = fileId,
            Loid = oid
        };

        await using var stream = await loManager.OpenReadWriteAsync(oid);

        await pReader.CopyToAsync(stream);

        await _db.AddAsync(lo);
        await _db.SaveChangesAsync();

        return StatusCodes.Status200OK;
    }
}


// Bytea streaming example:
//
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
//