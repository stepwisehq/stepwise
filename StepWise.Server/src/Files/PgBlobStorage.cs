using System.Buffers;
using System.Data;
using System.IO.Pipelines;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;
using StepWise.Data.Models;

namespace StepWise.Services.Storage;

public class PgBlobStorage(StepWiseDbContext db)
{
    private const int ChunkSize = 64 * 1024;

    public async Task<int> ReadAsync(Guid id, PipeWriter writer, CancellationToken cancellationToken = default)
    {
        var blob = await db.LargeObjects.FindAsync([id], cancellationToken);
        if (blob is null) return StatusCodes.Status404NotFound;

        var connection = (NpgsqlConnection)db.Database.GetDbConnection();
        if (connection.State != ConnectionState.Open) await db.Database.OpenConnectionAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await using var command = new NpgsqlCommand("SELECT lo_get($1, $2, $3)", connection);
        command.Parameters.AddWithValue(NpgsqlDbType.Oid, blob.Loid);
        var offset = new NpgsqlParameter<long> { TypedValue = 0 };
        command.Parameters.Add(offset);
        command.Parameters.AddWithValue(NpgsqlDbType.Integer, ChunkSize);

        while (true)
        {
            var bytes = (byte[])(await command.ExecuteScalarAsync(cancellationToken))!;
            if (bytes.Length == 0) break;

            var result = await writer.WriteAsync(bytes, cancellationToken);
            if (result.IsCanceled) throw new OperationCanceledException(cancellationToken);
            if (result.IsCompleted || bytes.Length < ChunkSize) break;
            offset.TypedValue += bytes.Length;
        }

        return StatusCodes.Status200OK;
    }

    public async Task<int> SaveAsync(Guid fileId, PipeReader reader, CancellationToken cancellationToken = default)
    {
        var connection = (NpgsqlConnection)db.Database.GetDbConnection();
        if (connection.State != ConnectionState.Open) await db.Database.OpenConnectionAsync(cancellationToken);
        await using var create = new NpgsqlCommand("SELECT lo_create(0)", connection);
        var oid = (uint)(await create.ExecuteScalarAsync(cancellationToken))!;
        await using var write = new NpgsqlCommand("SELECT lo_put($1, $2, $3)", connection);
        write.Parameters.AddWithValue(NpgsqlDbType.Oid, oid);
        var offset = new NpgsqlParameter<long> { TypedValue = 0 };
        write.Parameters.Add(offset);
        var data = write.Parameters.AddWithValue(NpgsqlDbType.Bytea, Array.Empty<byte>());

        while (true)
        {
            var result = await reader.ReadAsync(cancellationToken);
            if (result.IsCanceled) throw new OperationCanceledException(cancellationToken);
            var remaining = result.Buffer;
            while (!remaining.IsEmpty)
            {
                var chunk = remaining.Slice(0, Math.Min(remaining.Length, ChunkSize));
                data.Value = chunk.ToArray();
                await write.ExecuteNonQueryAsync(cancellationToken);
                offset.TypedValue += chunk.Length;
                remaining = remaining.Slice(chunk.End);
            }
            reader.AdvanceTo(result.Buffer.End);
            if (result.IsCompleted) break;
        }

        db.LargeObjects.Add(new LargeObjectBlob { Id = fileId, Loid = oid });
        await db.SaveChangesAsync(cancellationToken);
        return StatusCodes.Status200OK;
    }
}
