using System.IO.Pipelines;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using NpgsqlTypes;
using StepWise.Data.Models;
using StepWise.Services.Storage;

namespace StepWise.Server.Tests;

[Collection(ServerIntegrationCollection.Name)]
public class PgBlobStorageTests(ServerIntegrationFixture fixture)
{
    [Theory]
    [InlineData(0)]
    [InlineData(200_003)]
    public async Task SaveAsync_BinaryContent_RoundTrips(int length)
    {
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var storage = scope.ServiceProvider.GetRequiredService<PgBlobStorage>();
        var bytes = new byte[length];
        new Random(42).NextBytes(bytes);
        await using var transaction = await db.Database.BeginTransactionAsync();
        var blob = await CreateBlobAsync(db, length);
        var reader = PipeReader.Create(new MemoryStream(bytes));
        try
        {
            Assert.Equal(200, await storage.SaveAsync(blob.Id, reader));
        }
        finally
        {
            await reader.CompleteAsync();
        }
        Assert.Same(transaction, db.Database.CurrentTransaction);
        await transaction.CommitAsync();

        Assert.Equal(bytes, await ReadAsync(storage, blob.Id));
    }

    [Fact]
    public async Task ReadAsync_ExistingLargeObjectOid_ReturnsContent()
    {
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var storage = scope.ServiceProvider.GetRequiredService<PgBlobStorage>();
        var bytes = "existing PostgreSQL large object"u8.ToArray();
        var blob = await CreateBlobAsync(db, bytes.Length);
        await db.Database.OpenConnectionAsync();
        var connection = (NpgsqlConnection)db.Database.GetDbConnection();
        await using var create = new NpgsqlCommand("SELECT lo_from_bytea(0, $1)", connection);
        create.Parameters.AddWithValue(NpgsqlDbType.Bytea, bytes);
        var oid = (uint)(await create.ExecuteScalarAsync())!;
        db.LargeObjects.Add(new LargeObjectBlob { Id = blob.Id, Loid = oid });
        await db.SaveChangesAsync();

        Assert.Equal(bytes, await ReadAsync(storage, blob.Id));
    }

    [Fact]
    public async Task SaveAsync_CallerRollsBack_RemovesMetadataAndLargeObject()
    {
        Guid id;
        uint oid;
        await using (var scope = fixture.Factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
            var storage = scope.ServiceProvider.GetRequiredService<PgBlobStorage>();
            await using var transaction = await db.Database.BeginTransactionAsync();
            var blob = await CreateBlobAsync(db, 3);
            id = blob.Id;
            var reader = PipeReader.Create(new MemoryStream(new byte[] { 0, 255, 1 }));
            try
            {
                await storage.SaveAsync(id, reader);
            }
            finally
            {
                await reader.CompleteAsync();
            }
            oid = (await db.LargeObjects.FindAsync(id))!.Loid;
            Assert.Same(transaction, db.Database.CurrentTransaction);
            await transaction.RollbackAsync();
        }

        await using var verification = fixture.Factory.Services.CreateAsyncScope();
        var verificationDb = verification.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        Assert.False(await verificationDb.LargeObjects.AnyAsync(blob => blob.Id == id));
        Assert.False(await verificationDb.Files.AnyAsync(blob => blob.Id == id));
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var exists = new NpgsqlCommand("SELECT EXISTS (SELECT FROM pg_largeobject_metadata WHERE oid = $1)", connection);
        exists.Parameters.AddWithValue(NpgsqlDbType.Oid, oid);
        Assert.False((bool)(await exists.ExecuteScalarAsync())!);
    }

    private async Task<Blob> CreateBlobAsync(StepWiseDbContext db, int length)
    {
        var blob = new Blob
        {
            Id = Guid.NewGuid(), OrgId = fixture.Authorization.OrganizationAId,
            ContainerName = "default", Name = $"large-object-{Guid.NewGuid():N}",
            MediaType = "application/octet-stream", Size = length,
        };
        db.Add(blob);
        await db.SaveChangesAsync();
        return blob;
    }

    private static async Task<byte[]> ReadAsync(PgBlobStorage storage, Guid id)
    {
        await using var output = new MemoryStream();
        var writer = PipeWriter.Create(output, new StreamPipeWriterOptions(leaveOpen: true));
        try
        {
            Assert.Equal(200, await storage.ReadAsync(id, writer));
        }
        finally
        {
            await writer.CompleteAsync();
        }
        return output.ToArray();
    }
}
