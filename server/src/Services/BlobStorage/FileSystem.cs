using System.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;

using StepWise.Data.Models;


namespace StepWise.Services.Storage;


public record CreateFileRequest {
    public int
    OrgId { get; init; }
    required public string
    MediaType { get; init; }
    required public string
    FileName { get; init; }
    required public int
    Length { get; init; }
}

public record StepWiseFileInfo {
    public Guid
    Id { get; init; }
    public int
    OrgId { get; init; }
    required public string
    MediaType { get; init; }
    public string?
    FileName { get; init; }
    required public int
    Length { get; init; }
}

public class FileSystem {
    private readonly ILogger<BlobStorage> _logger;
    private readonly StepWiseDbContext _db;
    private readonly BlobStorage _stor;


    public FileSystem(
        ILogger<BlobStorage> logger,
        StepWiseDbContext db,
        BlobStorage blobStore)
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
            FileName = blob.FileName,
            Length = blob.Length,
            Id = blob.Id,
        };

        return fileInfo;
    }

    public async Task<int> ReadAsync(Guid id, Stream stream) {
        var res = await _stor.ReadAsync(id, stream);

        return res;
    }

    public async Task<StepWiseFileInfo> SaveAsync(CreateFileRequest dto, Stream stream) {
        var npg = (NpgsqlConnection)_db.Database.GetDbConnection();
        if (npg.State != ConnectionState.Open) await npg.OpenAsync();
        await using var tx = await npg.BeginTransactionAsync();

        var fileId = Guid.NewGuid();

        var file = new Blob() {
            Id = fileId,
            OrgId = dto.OrgId,
            MediaType = dto.MediaType,
            FileName = dto.FileName,
            Length = dto.Length,
        };
        await _db.AddAsync(file);
        await _db.SaveChangesAsync();

        await _stor.SaveAsync(fileId, stream);

        await tx.CommitAsync();

        var fileInfo = new StepWiseFileInfo {
            OrgId = dto.OrgId,
            MediaType = dto.MediaType,
            FileName = dto.FileName,
            Length = dto.Length,
            Id = file.Id,
        };

        return fileInfo;
    }
}