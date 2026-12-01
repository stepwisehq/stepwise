using System.Data;
using System.IO.Pipelines;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;

using StepWise.Data.Models;


namespace StepWise.Services.Storage;


public record CreateFileRequest {
    public int
    OrgId { get; init; }
    public required string
    ContainerName { get; init; }
    required public string
    MediaType { get; init; }
    required public string
    Name { get; init; }
    required public long
    Size { get; init; }
}

public record StepWiseFileInfo {
    public Guid
    Id { get; init; }
    public int
    OrgId { get; init; }
    required public string
    MediaType { get; init; }
    public string?
    Name { get; init; }
    required public long
    Size { get; init; }
}

public class FileSystem {
    private readonly ILogger<PgBlobStorage> _logger;
    private readonly StepWiseDbContext _db;
    private readonly PgBlobStorage _stor;


    public FileSystem(
        ILogger<PgBlobStorage> logger,
        StepWiseDbContext db,
        PgBlobStorage blobStore)
    {
        _logger = logger;
        _db = db;
        _stor = blobStore;
    }

    public async Task<StepWiseFileInfo?> GetFileInfoAsync(Guid id) {
        var blob = await _db.Files.FindAsync(id);

        if (blob == null) return null;

        var fileInfo = new StepWiseFileInfo {
            OrgId = blob.OrgId,
            MediaType = blob.MediaType,
            Name = blob.Name,
            Size = blob.Size,
            Id = blob.Id,
        };

        return fileInfo;
    }

    public async Task<int> ReadAsync(Guid id, PipeWriter pWriter) =>
        await _stor.ReadAsync(id, pWriter);

    public async Task<Blob> SaveAsync(CreateFileRequest dto, PipeReader pReader) {
        var npg = (NpgsqlConnection)_db.Database.GetDbConnection();
        if (npg.State != ConnectionState.Open) await npg.OpenAsync();

        var fileId = Guid.CreateVersion7();

        var file = new Blob() {
            Id = fileId,
            ContainerName = dto.ContainerName,
            OrgId = dto.OrgId,
            MediaType = dto.MediaType,
            Name = dto.Name,
            Size = dto.Size,
        };
        await _db.AddAsync(file);
        await _db.SaveChangesAsync();

        await _stor.SaveAsync(fileId, pReader);

        return file;
    }
}