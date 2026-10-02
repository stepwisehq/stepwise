using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pgvector;
using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.Search;

namespace StepWise.Server.Test;

[Collection(ServerIntegrationCollection.Name)]
public class KeywordIndexingTests(ServerIntegrationFixture fixture)
{
    [Fact]
    public async Task PublishAndRename_NoModel_PreservesKeywordSearchAndTenantIsolation()
    {
        var auth = fixture.Authorization;
        var runbook = await AuthorizationTestRunbooks.CreateAsync(
            fixture.Factory, auth, auth.OrganizationAId, auth.OrganizationAUser, "keyword initial title");
        using var client = auth.CreateClient(fixture.Factory, auth.OrganizationAUser);

        await PublishAsync(client, auth.OrganizationAId, runbook, "uniquepublishedword recovery instructions");
        var results = await SearchAsync(client, auth.OrganizationAId, "uniquepublishedword");
        Assert.Contains(results, result => result.RunbookId == runbook.Id && result.Text.Contains("uniquepublishedword"));
        await AssertNoEmbeddingAsync(runbook.DocId);

        var renamed = await client.PutAsJsonAsync(
            $"/api/v1/orgs/{auth.OrganizationAId}/runbooks/{runbook.Id}",
            new RunbookUpdateDto { Name = "uniquerenamedtitle" });
        renamed.EnsureSuccessStatusCode();
        Assert.Contains(await SearchAsync(client, auth.OrganizationAId, "uniquerenamedtitle"), result => result.RunbookId == runbook.Id);
        Assert.Contains(await SearchAsync(client, auth.OrganizationAId, "uniquepublishedword"), result => result.RunbookId == runbook.Id);

        using var bothClient = auth.CreateClient(fixture.Factory, auth.BothOrganizationsUser);
        Assert.DoesNotContain(await SearchAsync(bothClient, auth.OrganizationBId, "uniquepublishedword"), result => result.RunbookId == runbook.Id);
        await PublishAsync(client, auth.OrganizationAId, runbook, "uniquereplacementword");
        Assert.DoesNotContain(await SearchAsync(client, auth.OrganizationAId, "uniquepublishedword"), result => result.RunbookId == runbook.Id);
        Assert.Contains(await SearchAsync(client, auth.OrganizationAId, "uniquereplacementword"), result => result.RunbookId == runbook.Id);
        await AssertNoEmbeddingAsync(runbook.DocId);
    }

    [Fact]
    public async Task ExistingVectors_DisabledMode_PreservesMetadataInvalidatesPublicationAndCleansDeletion()
    {
        var auth = fixture.Authorization;
        var runbook = await AuthorizationTestRunbooks.CreateAsync(
            fixture.Factory, auth, auth.OrganizationAId, auth.OrganizationAUser, "keyword vector lifecycle");
        using var client = auth.CreateClient(fixture.Factory, auth.OrganizationAUser);
        var embeddingId = await SeedEmbeddingAsync(runbook.DocId);
        var rename = await client.PutAsJsonAsync(
            $"/api/v1/orgs/{auth.OrganizationAId}/runbooks/{runbook.Id}",
            new RunbookUpdateDto { Name = "keyword preserved vectors" });
        rename.EnsureSuccessStatusCode();
        await using (var scope = fixture.Factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
            var embedding = await db.SemanticEmbeddings.Include(row => row.Chunks).SingleAsync(row => row.Id == embeddingId);
            Assert.Equal(auth.OrganizationAId, embedding.OrgId);
            Assert.Equal(runbook.WorkspaceId, embedding.WorkspaceId);
            Assert.Single(embedding.Chunks);
            Assert.Equal("oldsemanticcontent", embedding.Chunks[0].Text);
        }
        await PublishAsync(client, auth.OrganizationAId, runbook, "new published content");
        await AssertNoEmbeddingAsync(runbook.DocId);
        await AssertNoChunksAsync(embeddingId);

        embeddingId = await SeedEmbeddingAsync(runbook.DocId);
        var delete = await client.DeleteAsync($"/api/v1/orgs/{auth.OrganizationAId}/runbooks/{runbook.Id}");
        delete.EnsureSuccessStatusCode();
        await AssertNoEmbeddingAsync(runbook.DocId);
        await AssertNoChunksAsync(embeddingId);

        var documentOnly = await AuthorizationTestRunbooks.CreateAsync(
            fixture.Factory, auth, auth.OrganizationAId, auth.OrganizationAUser, "keyword document cascade");
        embeddingId = await SeedEmbeddingAsync(documentOnly.DocId);
        await using (var scope = fixture.Factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
            db.Docs.Remove(await db.Docs.SingleAsync(doc => doc.Id == documentOnly.DocId));
            await db.SaveChangesAsync();
        }
        await AssertNoEmbeddingAsync(documentOnly.DocId);
        await AssertNoChunksAsync(embeddingId);
    }

    private async Task<Guid> SeedEmbeddingAsync(Guid documentId)
    {
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var id = Guid.CreateVersion7();
        db.SemanticEmbeddings.Add(new()
        {
            Id = id,
            OrgId = fixture.Authorization.OrganizationBId,
            WorkspaceId = 0,
            DocumentId = documentId,
            IndexedSnapshotVersion = 0,
            Chunks = [new()
            {
                EmbeddingId = id, Ordinal = 0, Text = "oldsemanticcontent",
                FromPosition = 0, ToPosition = 1,
                Vector = new Vector(Enumerable.Repeat(1f, NomicEmbeddingProfile.Dimensions).ToArray()),
            }],
        });
        await db.SaveChangesAsync();
        return id;
    }

    private async Task PublishAsync(HttpClient client, int orgId, RunbookDto runbook, string text)
    {
        await using (var scope = fixture.Factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
            var version = await db.DocSnapshots.Where(snapshot => snapshot.DocId == runbook.DocId).MaxAsync(snapshot => snapshot.Version) + 1;
            db.DocSnapshots.Add(new()
            {
                DocId = runbook.DocId, Version = version,
                DocJson = JsonSerializer.SerializeToElement(new
                {
                    type = "doc", content = new[] { new { type = "paragraph", content = new[] { new { type = "text", text } } } },
                }),
            });
            await db.SaveChangesAsync();
        }
        var response = await client.PostAsync($"/api/v1/orgs/{orgId}/runbooks/{runbook.Id}/publish", null);
        response.EnsureSuccessStatusCode();
    }

    private static async Task<List<RunbookFtsDto>> SearchAsync(HttpClient client, int orgId, string query) =>
        (await client.GetFromJsonAsync<List<RunbookFtsDto>>($"/api/v1/orgs/{orgId}/runbooks/search?search={query}"))!;

    private async Task AssertNoEmbeddingAsync(Guid documentId)
    {
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        Assert.False(await db.SemanticEmbeddings.AnyAsync(row => row.DocumentId == documentId));
    }

    private async Task AssertNoChunksAsync(Guid embeddingId)
    {
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        Assert.False(await db.SemanticEmbeddingChunks.AnyAsync(row => row.EmbeddingId == embeddingId));
    }
}
