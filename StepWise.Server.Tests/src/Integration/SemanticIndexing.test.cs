using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OpenAI.Embeddings;
using Microsoft.Extensions.DependencyInjection;
using Pgvector;
using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.Documents;
using StepWise.Prose.Model;
using StepWise.Search;
using StepWise.Services;
using System.ClientModel;

namespace StepWise.Server.Tests;

[Collection(SemanticIntegrationCollection.Name)]
[Trait("Category", "RealInference")]
public class SemanticIndexingTests(SemanticIntegrationFixture fixture)
{
    private readonly SemanticWebApplicationFactory _factory = fixture.Factory;

    [Fact]
    public async Task DisablePublishReenable_RemovesStaleSemanticContentAndReusesUnchangedVectors()
    {
        var changed = await CreatePageAsync("transition changed");
        var unchanged = await CreatePageAsync(changed, "transition unchanged");
        await PublishDraftAsync(changed, CreateDocument("retired semantic content"));
        await PublishDraftAsync(unchanged, CreateDocument("unchanged semantic content"));
        var changedEmbedding = (await ReadEmbeddingAsync(changed.Page.DocId))!;
        var unchangedEmbedding = (await ReadEmbeddingAsync(unchanged.Page.DocId))!;

        await using (var disabled = new CustomWebApplicationFactory<Program>(fixture.ConnectionString))
        {
            var auth = await AuthorizationTestContext.CreateAsync(disabled);
            var user = auth.OrganizationAUser with { OrganizationIds = [changed.OrgId] };
            using var client = auth.CreateClient(disabled, user);
            await AddDraftAsync(changed.Page.DocId, CreateDocument("replacement published content"));
            var publish = await client.PostAsync(PublishPath(changed), null);
            publish.EnsureSuccessStatusCode();
            var rename = await client.PutAsJsonAsync(
                $"/api/v1/orgs/{unchanged.OrgId}/pages/{unchanged.Page.Id}",
                new PageUpdateDto { Name = "transition unchanged renamed" });
            rename.EnsureSuccessStatusCode();
        }

        Assert.Null(await ReadEmbeddingAsync(changed.Page.DocId));
        Assert.Equal(0, await ReadChunkCountAsync(changedEmbedding.Id));
        AssertEmbeddingEqual(unchangedEmbedding, (await ReadEmbeddingAsync(unchanged.Page.DocId))!);
        var results = await changed.Client.GetFromJsonAsync<List<PageFtsDto>>(SearchPath(changed.OrgId, "retired"));
        Assert.DoesNotContain(results!, result => result.PageId == changed.Page.Id);
        var unchangedResults = await changed.Client.GetFromJsonAsync<List<PageFtsDto>>(SearchPath(changed.OrgId, "unchanged"));
        Assert.Contains(unchangedResults!, result => result.PageId == unchanged.Page.Id);
        await PublishDraftAsync(changed, CreateDocument("newly embedded content"));
        Assert.NotNull(await ReadEmbeddingAsync(changed.Page.DocId));
    }

    [Fact]
    public async Task PublishAndReadBack_PersistsTraceableNearLimitEmbeddingWithOrderedChunks()
    {
        var testPage = await CreatePageAsync("semantic readback");
        var nearLimitText = string.Concat(Enumerable.Repeat("a!", 980));
        var documentJson = CreateDocument("API service recovery", nearLimitText);
        var version = await AddDraftAsync(testPage.Page.DocId, documentJson);

        var schemas = _factory.Services.GetRequiredService<DocumentSchemas>();
        var localChunks = new SemanticChunker(_factory.Services.GetRequiredService<NomicEmbeddingProfile>())
            .Chunk(Node.FromJSON(schemas["v0"], NodeDto.FromJson(documentJson)));

        var response = await testPage.Client.PostAsync(PublishPath(testPage), null);
        Assert.True(
            response.IsSuccessStatusCode,
            $"Local prepared counts: {string.Join(", ", localChunks.Select(chunk => chunk.TokenCount))}\n" +
            await response.Content.ReadAsStringAsync());

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var schema = scope.ServiceProvider.GetRequiredService<DocumentSchemas>()["v0"];
        var document = Node.FromJSON(schema, NodeDto.FromJson(documentJson));
        var fts = await db.PageFts.AsNoTracking().SingleAsync(row => row.PageId == testPage.Page.Id);
        var embedding = await db.SemanticEmbeddings
            .Include(row => row.Chunks)
            .AsNoTracking()
            .SingleAsync(row => row.DocumentId == testPage.Page.DocId);
        embedding.Chunks.Sort((left, right) => left.Ordinal.CompareTo(right.Ordinal));

        Assert.Contains("API service recovery", fts.DocString);
        Assert.Contains(localChunks, chunk => chunk.TokenCount >= 1_900);
        Assert.Equal(testPage.OrgId, embedding.OrgId);
        Assert.Equal(testPage.WorkspaceId, embedding.WorkspaceId);
        Assert.Equal(testPage.Page.DocId, embedding.DocumentId);
        Assert.Equal(version, embedding.IndexedSnapshotVersion);
        Assert.Equal(localChunks.Count, embedding.Chunks.Count);

        foreach (var (localChunk, storedChunk) in localChunks.Zip(embedding.Chunks))
        {
            Assert.Equal(localChunk.Text, storedChunk.Text);
            Assert.Equal(localChunk.From, storedChunk.FromPosition);
            Assert.Equal(localChunk.To, storedChunk.ToPosition);
            Assert.Equal(NomicEmbeddingProfile.Dimensions, storedChunk.Vector.ToArray().Length);
            Assert.All(storedChunk.Vector.ToArray(), value => Assert.True(float.IsFinite(value)));
            Assert.Equal(
                storedChunk.Text,
                document.TextBetween(storedChunk.FromPosition, storedChunk.ToPosition, "\n"));
        }

        Assert.Null(db.Model.FindEntityType(typeof(SemanticEmbedding))!.FindProperty("TokenCount"));
        Assert.Null(db.Model.FindEntityType(typeof(SemanticEmbeddingChunk))!.FindProperty("TokenCount"));
        Assert.Null(db.Model.FindEntityType(typeof(SemanticEmbedding))!.FindProperty("PageId"));
        Assert.Null(db.Model.FindEntityType(typeof(SemanticEmbedding))!.FindProperty("EmbeddingSpace"));
        Assert.Null(db.Model.FindEntityType(typeof(SemanticEmbedding))!.FindProperty("Dimensions"));
    }

    [Fact]
    public async Task LifecycleAndIsolation_ReplacePreserveAndCleanUpWithoutCrossTenantChanges()
    {
        var first = await CreatePageAsync("semantic lifecycle one");
        var second = await CreatePageAsync("semantic lifecycle two");

        await PublishDraftAsync(first, CreateDocument("first organization original content"));
        await PublishDraftAsync(second, CreateDocument("second organization isolated content"));

        var firstBefore = await ReadEmbeddingAsync(first.Page.DocId)
            ?? throw new InvalidOperationException("The first embedding was not created.");
        var secondBefore = await ReadEmbeddingAsync(second.Page.DocId)
            ?? throw new InvalidOperationException("The second embedding was not created.");
        var replacementVersion = await PublishDraftAsync(
            first,
            CreateDocument("first organization replacement", "with a second chunk"));
        var firstReplacement = await ReadEmbeddingAsync(first.Page.DocId)
            ?? throw new InvalidOperationException("The replacement embedding was not created.");

        Assert.Equal(replacementVersion, firstReplacement.IndexedSnapshotVersion);
        Assert.NotEqual(firstBefore.Id, firstReplacement.Id);
        Assert.NotEmpty(firstReplacement.Chunks);
        Assert.Equal(Enumerable.Range(0, firstReplacement.Chunks.Count), firstReplacement.Chunks.Select(row => row.Ordinal));
        Assert.Equal(0, await ReadChunkCountAsync(firstBefore.Id));
        AssertEmbeddingEqual(
            secondBefore,
            await ReadEmbeddingAsync(second.Page.DocId)
                ?? throw new InvalidOperationException("The neighboring embedding was removed."));

        var replacementVectors = firstReplacement.Chunks.ToDictionary(
            chunk => chunk.Ordinal,
            chunk => chunk.Vector.ToArray());
        _factory.EmbeddingFailure.Enabled = true;
        try
        {
            var renameResponse = await first.Client.PutAsJsonAsync(
                $"/api/v1/orgs/{first.OrgId}/pages/{first.Page.Id}",
                new PageUpdateDto { Name = "semantic lifecycle renamed" });
            renameResponse.EnsureSuccessStatusCode();
        }
        finally
        {
            _factory.EmbeddingFailure.Enabled = false;
        }

        var renamed = await ReadEmbeddingAsync(first.Page.DocId)
            ?? throw new InvalidOperationException("The renamed embedding was removed.");
        Assert.Equal(firstReplacement.Id, renamed.Id);
        Assert.Equal(replacementVectors.Keys, renamed.Chunks.Select(row => row.Ordinal));
        Assert.All(renamed.Chunks, row => Assert.Equal(replacementVectors[row.Ordinal], row.Vector.ToArray()));

        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
            var fts = await db.PageFts.AsNoTracking().SingleAsync(row => row.PageId == first.Page.Id);
            Assert.Equal("semantic lifecycle renamed", fts.Name);
        }

        _factory.EmbeddingFailure.Enabled = true;
        try
        {
            await PublishDraftAsync(first, CreateEmptyDocument());
        }
        finally
        {
            _factory.EmbeddingFailure.Enabled = false;
        }
        var emptyEmbedding = await ReadEmbeddingAsync(first.Page.DocId)
            ?? throw new InvalidOperationException("Empty content should retain its embedding parent.");
        Assert.Equal(first.Page.DocId, emptyEmbedding.DocumentId);
        Assert.Empty(emptyEmbedding.Chunks);

        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
            var fts = await db.PageFts.AsNoTracking().SingleAsync(row => row.PageId == first.Page.Id);
            Assert.Equal("", fts.DocString);
        }

        var deleteFirst = await first.Client.DeleteAsync($"/api/v1/orgs/{first.OrgId}/pages/{first.Page.Id}");
        deleteFirst.EnsureSuccessStatusCode();
        Assert.Null(await ReadEmbeddingAsync(first.Page.DocId));
        Assert.True(await DocumentExistsAsync(first.Page.DocId));
        await VerifyDocumentCascadeAsync(first);
        AssertEmbeddingEqual(
            secondBefore,
            await ReadEmbeddingAsync(second.Page.DocId)
                ?? throw new InvalidOperationException("The neighboring embedding was removed."));

        var deleteSecond = await second.Client.DeleteAsync($"/api/v1/orgs/{second.OrgId}/pages/{second.Page.Id}");
        deleteSecond.EnsureSuccessStatusCode();
        Assert.Null(await ReadEmbeddingAsync(second.Page.DocId));
        Assert.True(await DocumentExistsAsync(second.Page.DocId));
        Assert.Equal(0, await ReadChunkCountAsync(secondBefore.Id));
    }

    [Fact]
    public async Task FailedRepublish_RollsBackPublicationFtsAndEmbeddings()
    {
        var testPage = await CreatePageAsync("semantic rollback");
        await PublishDraftAsync(testPage, CreateDocument("stable published content"));

        var before = await ReadIndexStateAsync(testPage);
        var failedVersion = await AddDraftAsync(
            testPage.Page.DocId,
            CreateDocument("content that must not publish"));

        _factory.EmbeddingFailure.Enabled = true;
        HttpResponseMessage response;
        try
        {
            response = await testPage.Client.PostAsync(PublishPath(testPage), null);
        }
        finally
        {
            _factory.EmbeddingFailure.Enabled = false;
        }

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var after = await ReadIndexStateAsync(testPage);

        Assert.Equal(before.PublicationId, after.PublicationId);
        Assert.Equal(before.PublishedVersion, after.PublishedVersion);
        Assert.NotEqual(failedVersion, after.PublishedVersion);
        Assert.Equal(before.PublicationCount, after.PublicationCount);
        Assert.Equal(before.FtsName, after.FtsName);
        Assert.Equal(before.FtsDocument, after.FtsDocument);
        AssertEmbeddingEqual(before.Embedding, after.Embedding);
    }

    [Fact]
    public async Task FailedLaterEmbeddingBatch_RollsBackPublicationFtsAndEmbeddings()
    {
        var testPage = await CreatePageAsync("semantic later batch rollback");
        await PublishDraftAsync(testPage, CreateDocument("stable published content"));

        var before = await ReadIndexStateAsync(testPage);
        var paragraphs = Enumerable.Range(0, OpenAiEmbeddingClient.MaxBatchSize + 1)
            .Select(index => new string((char)('a' + index % 26), 1_844))
            .ToArray();
        var documentJson = CreateDocument(paragraphs);
        var schemas = _factory.Services.GetRequiredService<DocumentSchemas>();
        var chunks = new SemanticChunker(_factory.Services.GetRequiredService<NomicEmbeddingProfile>())
            .Chunk(Node.FromJSON(schemas["v0"], NodeDto.FromJson(documentJson)));
        Assert.Equal(OpenAiEmbeddingClient.MaxBatchSize + 1, chunks.Count);
        await AddDraftAsync(testPage.Page.DocId, documentJson);

        var failure = _factory.EmbeddingFailure;
        failure.ResetObservations();
        failure.FailAfterRequests = 1;
        HttpResponseMessage response;
        try
        {
            response = await testPage.Client.PostAsync(PublishPath(testPage), null);
        }
        finally
        {
            failure.FailAfterRequests = null;
        }

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.True(failure.RequestCount > 1);
        var after = await ReadIndexStateAsync(testPage);
        Assert.Equal(before.PublicationId, after.PublicationId);
        Assert.Equal(before.PublishedVersion, after.PublishedVersion);
        Assert.Equal(before.PublicationCount, after.PublicationCount);
        Assert.Equal(before.FtsName, after.FtsName);
        Assert.Equal(before.FtsDocument, after.FtsDocument);
        AssertEmbeddingEqual(before.Embedding, after.Embedding);
    }

    [Fact]
    public async Task FailedRunbookRepublish_RollsBackPublicationAndWorkflowRevision()
    {
        var testPage = await CreatePageAsync("semantic runbook rollback", isRunbook: true);
        await PublishDraftAsync(testPage, CreateRunbookDocument("stable runbook content"));

        var before = await ReadIndexStateAsync(testPage);
        var workflowRevisionsBefore = await CountWorkflowRevisionsAsync(testPage.Page.WorkflowRef!.Id);
        await AddDraftAsync(testPage.Page.DocId, CreateRunbookDocument("runbook content that must not publish"));

        _factory.EmbeddingFailure.Enabled = true;
        HttpResponseMessage response;
        try
        {
            response = await testPage.Client.PostAsync(PublishPath(testPage), null);
        }
        finally
        {
            _factory.EmbeddingFailure.Enabled = false;
        }

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var after = await ReadIndexStateAsync(testPage);
        Assert.Equal(before.PublicationId, after.PublicationId);
        Assert.Equal(before.PublishedVersion, after.PublishedVersion);
        Assert.Equal(before.PublicationCount, after.PublicationCount);
        Assert.Equal(workflowRevisionsBefore, await CountWorkflowRevisionsAsync(testPage.Page.WorkflowRef.Id));
        Assert.Equal(before.FtsDocument, after.FtsDocument);
        AssertEmbeddingEqual(before.Embedding, after.Embedding);
    }

    [Fact]
    public async Task TeiTokenUsage_RepresentativePreparedInputs_MatchesBundledTokenizer()
    {
        var provider = _factory.Services.GetRequiredService<NomicEmbeddingProfile>();
        var client = _factory.Services.GetRequiredService<EmbeddingClient>();
        var inputs = new[]
        {
            provider.PrepareDocumentInput("API service recovery"),
            provider.PrepareQueryInput("recover the API"),
        };

        var generated = (await client.GenerateEmbeddingsAsync(inputs)).Value;

        Assert.Equal(inputs.Sum(provider.CountTokens), generated.Usage.InputTokenCount);
        Assert.All(generated, embedding => Assert.Equal(NomicEmbeddingProfile.Dimensions, embedding.ToFloats().Length));
    }

    [Fact]
    public async Task TeiInputBeyondModelLimit_FailsWithoutTruncation()
    {
        var provider = _factory.Services.GetRequiredService<NomicEmbeddingProfile>();
        var client = _factory.Services.GetRequiredService<EmbeddingClient>();
        var input = provider.PrepareDocumentInput(string.Join(' ', Enumerable.Repeat("service", 8_200)));
        Assert.True(provider.CountTokens(input) > 8_192);

        await Assert.ThrowsAsync<ClientResultException>(() => client.GenerateEmbeddingsAsync([input]));
    }

    [Fact]
    public async Task Search_UsesBestPublishedChunkAndFiltersWeakAndCrossTenantResults()
    {
        var bestChunkPage = await CreatePageAsync("semantic best chunk");
        var otherPage = await CreatePageAsync(bestChunkPage, "semantic other result");
        var weakPage = await CreatePageAsync(bestChunkPage, "semantic weak result");
        var isolatedPage = await CreatePageAsync("semantic isolated result");
        const string winningChunk = "<script>alert(1)</script> & choose the standby route";

        await PublishDraftAsync(bestChunkPage, CreateDocument("discarded chunk", winningChunk));
        await PublishDraftAsync(otherPage, CreateDocument("another published document"));
        await PublishDraftAsync(weakPage, CreateDocument("unrelated published document"));
        await PublishDraftAsync(isolatedPage, CreateDocument("tenant-isolated document"));
        await AddDraftAsync(bestChunkPage.Page.DocId, CreateDocument("draft-only secret"));

        const string query = "xylophonic quasar procedure";
        var provider = _factory.Services.GetRequiredService<NomicEmbeddingProfile>();
        var client = _factory.Services.GetRequiredService<OpenAiEmbeddingClient>();
        var queryVector = await client.EmbedQueryAsync(provider.PrepareQueryInput(query));
        var oppositeVector = queryVector.Select(value => -value).ToArray();

        await SetChunkVectorsAsync(bestChunkPage, oppositeVector, queryVector);
        await SetChunkVectorsAsync(otherPage, queryVector);
        await SetChunkVectorsAsync(weakPage, oppositeVector);
        await SetChunkVectorsAsync(isolatedPage, queryVector);

        var response = await bestChunkPage.Client.GetAsync(SearchPath(bestChunkPage.OrgId, query));
        response.EnsureSuccessStatusCode();
        var results = await response.Content.ReadFromJsonAsync<List<PageFtsDto>>()
            ?? throw new InvalidOperationException("Search did not return results.");

        Assert.Equal(2, results.Count);
        Assert.Equal(bestChunkPage.Page.Id, results[0].PageId);
        Assert.Equal(results.Count, results.Select(result => result.PageId).Distinct().Count());
        Assert.Contains(results, result => result.PageId == otherPage.Page.Id);
        Assert.DoesNotContain(results, result => result.PageId == weakPage.Page.Id);
        Assert.DoesNotContain(results, result => result.PageId == isolatedPage.Page.Id);
        Assert.Contains("&lt;script&gt;", results[0].Text);
        Assert.Contains("&amp;", results[0].Text);
        Assert.DoesNotContain("draft-only secret", results[0].Text);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("[]")]
    public async Task Search_QueryEmbeddingFailure_ReturnsRankedFullTextPageWithoutEmbedding(string? responseBody)
    {
        var testPage = await CreatePageAsync("unindexed placeholder");
        var rename = await testPage.Client.PutAsJsonAsync(
            $"/api/v1/orgs/{testPage.OrgId}/pages/{testPage.Page.Id}",
            new PageUpdateDto { Name = "semantic fallback title" });
        rename.EnsureSuccessStatusCode();
        Assert.Null(await ReadEmbeddingAsync(testPage.Page.DocId));

        _factory.EmbeddingFailure.Enabled = true;
        _factory.EmbeddingFailure.ResponseBody = responseBody;
        HttpResponseMessage response;
        try
        {
            response = await testPage.Client.GetAsync(SearchPath(testPage.OrgId, "semantic fallback title"));
        }
        finally
        {
            _factory.EmbeddingFailure.Enabled = false;
            _factory.EmbeddingFailure.ResponseBody = null;
        }

        response.EnsureSuccessStatusCode();
        var results = await response.Content.ReadFromJsonAsync<List<PageFtsDto>>()
            ?? throw new InvalidOperationException("Fallback search did not return results.");
        var result = Assert.Single(results);
        Assert.Equal(testPage.Page.Id, result.PageId);
    }

    [Fact]
    public async Task Search_QueryTimeoutFallsBackButCallerCancellationPropagates()
    {
        var testPage = await CreatePageAsync("timeout placeholder");
        var rename = await testPage.Client.PutAsJsonAsync(
            $"/api/v1/orgs/{testPage.OrgId}/pages/{testPage.Page.Id}",
            new PageUpdateDto { Name = "semantic timeout title" });
        rename.EnsureSuccessStatusCode();

        var failure = _factory.EmbeddingFailure;
        failure.ResetObservations();
        failure.Delay = TimeSpan.FromSeconds(10);
        try
        {
            var response = await testPage.Client.GetAsync(SearchPath(testPage.OrgId, "semantic timeout title"));
            response.EnsureSuccessStatusCode();
            var results = await response.Content.ReadFromJsonAsync<List<PageFtsDto>>()
                ?? throw new InvalidOperationException("Timeout fallback did not return results.");
            Assert.Equal(testPage.Page.Id, Assert.Single(results).PageId);
            await failure.CancellationObserved.WaitAsync(TimeSpan.FromSeconds(2));

            failure.ResetObservations();
            using var callerCancellation = new CancellationTokenSource();
            var cancelledRequest = testPage.Client.GetAsync(
                SearchPath(testPage.OrgId, "semantic timeout title"),
                callerCancellation.Token);
            await failure.RequestStarted.WaitAsync(TimeSpan.FromSeconds(2));
            callerCancellation.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cancelledRequest);
            await failure.CancellationObserved.WaitAsync(TimeSpan.FromSeconds(2));
        }
        finally
        {
            failure.Delay = TimeSpan.Zero;
        }
    }

    private async Task<SemanticTestPage> CreatePageAsync(string name, bool isRunbook = false)
    {
        var identity = Guid.NewGuid().ToString("N");
        var email = $"user-{identity}@org-{identity}.example";
        const string password = "password";
        var client = _factory.CreateClient();

        var registration = await client.PostAsJsonAsync(
            "/api/v1/auth/registration",
            new AuthRegisterDto { Email = email, Password = password });
        registration.EnsureSuccessStatusCode();

        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await users.FindByEmailAsync(email) ?? throw new InvalidOperationException("Test user was not created.");
            var token = await users.GenerateEmailConfirmationTokenAsync(user);
            Assert.True((await users.ConfirmEmailAsync(user, token)).Succeeded);
        }

        var login = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new AuthLoginDto { UserName = email, Password = password });
        login.EnsureSuccessStatusCode();
        var userDto = await login.Content.ReadFromJsonAsync<UserDto>()
            ?? throw new InvalidOperationException("Login did not return a user.");
        var orgId = userDto.OrgId ?? throw new InvalidOperationException("Test user has no organization.");

        int workspaceId;
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
            workspaceId = await db.Workspaces
                .Where(workspace => workspace.OrgId == orgId && workspace.IsDefault)
                .Select(workspace => workspace.Id)
                .SingleAsync();
        }

        var create = await client.PostAsJsonAsync(
            $"/api/v1/orgs/{orgId}/{workspaceId}/pages",
            new PageCreateDto { Name = name, IsRunbook = isRunbook });
        create.EnsureSuccessStatusCode();
        var page = await create.Content.ReadFromJsonAsync<PageDto>()
            ?? throw new InvalidOperationException("Page creation did not return a page.");

        return new(client, orgId, workspaceId, page);
    }

    private static async Task<SemanticTestPage> CreatePageAsync(
        SemanticTestPage owner,
        string name)
    {
        var create = await owner.Client.PostAsJsonAsync(
            $"/api/v1/orgs/{owner.OrgId}/{owner.WorkspaceId}/pages",
            new PageCreateDto { Name = name });
        create.EnsureSuccessStatusCode();
        var page = await create.Content.ReadFromJsonAsync<PageDto>()
            ?? throw new InvalidOperationException("Page creation did not return a page.");
        return new(owner.Client, owner.OrgId, owner.WorkspaceId, page);
    }

    private async Task<int> PublishDraftAsync(SemanticTestPage testPage, JsonElement documentJson)
    {
        var version = await AddDraftAsync(testPage.Page.DocId, documentJson);
        var response = await testPage.Client.PostAsync(PublishPath(testPage), null);
        response.EnsureSuccessStatusCode();
        return version;
    }

    private async Task<int> AddDraftAsync(Guid documentId, JsonElement documentJson)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var version = await db.DocSnapshots
            .Where(snapshot => snapshot.DocId == documentId)
            .MaxAsync(snapshot => snapshot.Version) + 1;
        db.DocSnapshots.Add(new DocSnapshot
        {
            DocId = documentId,
            Version = version,
            IsPublished = false,
            DocJson = documentJson,
        });
        await db.SaveChangesAsync();
        return version;
    }

    private async Task<SemanticEmbedding?> ReadEmbeddingAsync(Guid documentId)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var embedding = await db.SemanticEmbeddings
            .Include(row => row.Chunks)
            .AsNoTracking()
            .SingleOrDefaultAsync(row => row.DocumentId == documentId);
        embedding?.Chunks.Sort((left, right) => left.Ordinal.CompareTo(right.Ordinal));
        return embedding;
    }

    private async Task<bool> DocumentExistsAsync(Guid documentId)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        return await db.Docs.AnyAsync(doc => doc.Id == documentId);
    }

    private async Task<int> ReadChunkCountAsync(Guid embeddingId)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        return await db.SemanticEmbeddingChunks.CountAsync(chunk => chunk.EmbeddingId == embeddingId);
    }

    private async Task<int> CountWorkflowRevisionsAsync(Guid workflowId)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        return await db.WorkflowRevisions.CountAsync(revision => revision.WorkflowId == workflowId);
    }

    private async Task SetChunkVectorsAsync(
        SemanticTestPage testPage,
        params float[][] vectors)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var chunks = await db.SemanticEmbeddingChunks
            .Where(chunk => chunk.Embedding!.DocumentId == testPage.Page.DocId)
            .OrderBy(chunk => chunk.Ordinal)
            .ToListAsync();
        Assert.Equal(vectors.Length, chunks.Count);

        foreach (var (chunk, vector) in chunks.Zip(vectors))
        {
            db.Entry(chunk).Property(row => row.Vector).CurrentValue = new Vector(vector);
        }
        await db.SaveChangesAsync();
    }

    private async Task VerifyDocumentCascadeAsync(SemanticTestPage testPage)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var embeddingId = Guid.CreateVersion7();
        db.SemanticEmbeddings.Add(new SemanticEmbedding
        {
            Id = embeddingId,
            OrgId = testPage.OrgId,
            WorkspaceId = testPage.WorkspaceId,
            DocumentId = testPage.Page.DocId,
            IndexedSnapshotVersion = 0,
            Chunks =
            [
                new()
                {
                    EmbeddingId = embeddingId,
                    Ordinal = 0,
                    Text = "document cascade",
                    FromPosition = 0,
                    ToPosition = 1,
                    Vector = new Vector(new float[NomicEmbeddingProfile.Dimensions]),
                },
            ],
        });
        await db.SaveChangesAsync();

        var document = await db.Docs.SingleAsync(doc => doc.Id == testPage.Page.DocId);
        db.Docs.Remove(document);
        await db.SaveChangesAsync();

        Assert.False(await db.SemanticEmbeddings.AnyAsync(row => row.Id == embeddingId));
        Assert.False(await db.SemanticEmbeddingChunks.AnyAsync(row => row.EmbeddingId == embeddingId));
    }

    private async Task<SemanticIndexState> ReadIndexStateAsync(SemanticTestPage testPage)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var fts = await db.PageFts.AsNoTracking().SingleAsync(row => row.PageId == testPage.Page.Id);
        var currentPublication = await db.Pages
            .Where(page => page.Id == testPage.Page.Id)
            .Select(page => new
            {
                Id = page.CurrentPublicationId!.Value,
                page.CurrentPublication!.DocVersion,
            })
            .SingleAsync();
        var publicationCount = await db.PagePublications
            .CountAsync(publication => publication.Page.Id == testPage.Page.Id);
        var embedding = await db.SemanticEmbeddings
            .Include(row => row.Chunks)
            .AsNoTracking()
            .SingleAsync(row => row.DocumentId == testPage.Page.DocId);
        embedding.Chunks.Sort((left, right) => left.Ordinal.CompareTo(right.Ordinal));
        return new(currentPublication.Id, currentPublication.DocVersion, publicationCount, fts.Name, fts.DocString, embedding);
    }

    private static JsonElement CreateDocument(params string[] paragraphs) =>
        JsonSerializer.SerializeToElement(new
        {
            type = "doc",
            content = paragraphs.Select(text => new
            {
                type = "paragraph",
                content = new[] { new { type = "text", text } },
            }).ToArray(),
        });

    private static JsonElement CreateEmptyDocument() => JsonSerializer.SerializeToElement(new { type = "doc" });

    private static JsonElement CreateRunbookDocument(string text)
    {
        var stepId = Guid.NewGuid();
        return JsonSerializer.SerializeToElement(new
        {
            type = "doc",
            content = new object[]
            {
                new
                {
                    type = "swStep",
                    attrs = new
                    {
                        id = stepId,
                        step = new
                        {
                            type = "Task",
                            key = "Task",
                            id = stepId,
                            task = "TestTask",
                            end = true,
                        },
                    },
                    content = new[]
                    {
                        new
                        {
                            type = "paragraph",
                            content = new[] { new { type = "text", text } },
                        },
                    },
                },
            },
        });
    }

    private static string PublishPath(SemanticTestPage testPage) =>
        $"/api/v1/orgs/{testPage.OrgId}/pages/{testPage.Page.Id}/publish";

    private static string SearchPath(int orgId, string query) =>
        $"/api/v1/orgs/{orgId}/pages/search?search={Uri.EscapeDataString(query)}";

    private static void AssertEmbeddingEqual(
        SemanticEmbedding expected,
        SemanticEmbedding actual)
    {
        Assert.Equivalent(new
        {
            expected.Id,
            expected.OrgId,
            expected.WorkspaceId,
            expected.DocumentId,
            expected.IndexedSnapshotVersion,
        }, actual);
        Assert.Equal(expected.Chunks.Count, actual.Chunks.Count);
        foreach (var (expectedChunk, actualChunk) in expected.Chunks.Zip(actual.Chunks))
        {
            Assert.Equivalent(new
            {
                expectedChunk.EmbeddingId,
                expectedChunk.Ordinal,
                expectedChunk.Text,
                expectedChunk.FromPosition,
                expectedChunk.ToPosition,
            }, actualChunk);
            Assert.Equal(expectedChunk.Vector.ToArray(), actualChunk.Vector.ToArray());
        }
    }

    private record SemanticTestPage(
        HttpClient Client,
        int OrgId,
        int WorkspaceId,
        PageDto Page);

    private record SemanticIndexState(
        Guid PublicationId,
        int PublishedVersion,
        int PublicationCount,
        string FtsName,
        string FtsDocument,
        SemanticEmbedding Embedding);
}
