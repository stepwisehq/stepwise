using System.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;

using StepWise.Data.Models;


namespace StepWise.Services.Storage;

public class BlobStorage {
    private readonly ILogger<BlobStorage> _logger;
    private readonly StepWiseDbContext _db;


    public BlobStorage(
        ILogger<BlobStorage> logger,
        StepWiseDbContext db)
    {
        _logger = logger;
        _db = db;
    }

    public async Task<int> WriteBlobToStream(Guid id, Stream stream) {
        var blobInfo = await _db.LargeObjects.FindAsync(id);

        if (blobInfo == null) return StatusCodes.Status404NotFound;

        var npg = (NpgsqlConnection)_db.Database.GetDbConnection();
        if (npg.State != ConnectionState.Open) await npg.OpenAsync();
        var loManager = new NpgsqlLargeObjectManager(npg);

        await using var tx = await npg.BeginTransactionAsync();
        var blobSource = await loManager.OpenReadWriteAsync(blobInfo.Loid);
        await blobSource.CopyToAsync(stream);
        return StatusCodes.Status200OK;
    }

    public async Task<int> CreateFromStream(Guid fileId, Stream srcStream) {
        var npg = (NpgsqlConnection)_db.Database.GetDbConnection();
        if (npg.State != ConnectionState.Open) await npg.OpenAsync();
        var loManager = new NpgsqlLargeObjectManager(npg);

        var oid = await loManager.CreateAsync(0u);

        var lo = new LargeObjectBlob {
            Id = fileId,
            Loid = oid
        };

        await using var stream = await loManager.OpenReadWriteAsync(oid);

        await srcStream.CopyToAsync(stream);

        await _db.AddAsync(lo);
        await _db.SaveChangesAsync();

        return StatusCodes.Status200OK;
    }
}