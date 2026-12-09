using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.Hubs;
using StepWise.Documents;
using StepWise.Signaling;
using StepWise.Services;
using StepWise.Data;

namespace StepWise.Server.Tests;

[Collection(ServerIntegrationCollection.Name)]
public class DocHubAuthorizationTests(ServerIntegrationFixture fixture)
{
    private readonly CustomWebApplicationFactory<Program> _factory = fixture.Factory;
    private readonly AuthorizationTestContext _authorization = fixture.Authorization;

    [Fact]
    public async Task RemoteCommit_PostgresSignal_ReachesAuthorizedLocalWriter()
    {
        var documents = await CreateDocumentsAsync();
        await using var connection = await ConnectToDocumentAsync(
            _authorization.OrganizationAUser, documents.OrganizationADocumentId, mode: "write");
        Assert.NotNull(await connection.ReceiveInvocationAsync("Init", TimeSpan.FromSeconds(2)));

        await using var scope = _factory.Services.CreateAsyncScope();
        var docs = scope.ServiceProvider.GetRequiredService<DocService>();
        var outcome = await docs.Commit(new CommitDto {
            DocId = documents.OrganizationADocumentId,
            Version = 0,
            Ref = $"remote-{Guid.NewGuid():N}",
            Steps = JsonSerializer.SerializeToElement(Array.Empty<object>()),
        }, _authorization.OrganizationAUser.Id);
        var result = outcome switch {
            SavedDocumentCommit saved => saved,
            _ => throw new InvalidOperationException("Expected a saved commit."),
        };

        var services = new ServiceCollection();
        services.AddLogging(logging => logging.AddConsole());
        services.AddStepWiseDatabase(
            _factory.Services.GetRequiredService<IConfiguration>(),
            _factory.Services.GetRequiredService<IHostEnvironment>());
        services.AddStepWiseSignaling();
        services.AddSignal<DocumentCommitted>("documents.committed.v1");
        await using var remote = services.BuildServiceProvider();
        var transport = remote.GetServices<IHostedService>().Single();
        // The shared test factory disables all hosted services.
        using var listener = ActivatorUtilities.CreateInstance<PgNotifyService>(_factory.Services);
        using var relay = ActivatorUtilities.CreateInstance<DocumentSignalRelay>(_factory.Services);
        await relay.StartAsync(CancellationToken.None);
        await listener.StartAsync(CancellationToken.None);
        await transport.StartAsync(CancellationToken.None);
        try
        {
            var bus = remote.GetRequiredService<SignalBus>();
            var broadcast = connection.ReceiveInvocationAsync("Commit", TimeSpan.FromSeconds(10));
            // LISTEN is best-effort and may still be connecting when the host starts.
            while (!broadcast.IsCompleted)
            {
                bus.Publish(new DocumentCommitted(documents.OrganizationADocumentId, result.Commit.Version));
                await Task.WhenAny(broadcast, Task.Delay(100));
            }
            var received = await broadcast;
            Assert.NotNull(received);
            Assert.Equal(result.Commit.Ref, received.Value.GetProperty("arguments")[0][0].GetProperty("ref").GetString());
        }
        finally
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await transport.StopAsync(timeout.Token);
            await listener.StopAsync(timeout.Token);
            await relay.StopAsync(timeout.Token);
        }
    }

    [Fact]
    public async Task ConnectionInitialization_WithMatchingClaim_SendsDocumentMaterial()
    {
        var documents = await CreateDocumentsAsync();
        await using var connection = await ConnectToDocumentAsync(
            _authorization.OrganizationAUser,
            documents.OrganizationADocumentId,
            mode: "read");

        var initialization = await connection.ReceiveInvocationAsync("Init", TimeSpan.FromSeconds(2));
        Assert.NotNull(initialization);

        Assert.Equal("organization-a", ReadMaterialMarker(initialization.Value));
    }

    [Fact]
    public async Task ConnectionInitialization_WithoutMatchingClaim_ClosesWithoutDocumentMaterial()
    {
        var documents = await CreateDocumentsAsync();
        await using var connection = await ConnectToDocumentAsync(
            _authorization.OrganizationBUser,
            documents.OrganizationADocumentId,
            mode: "read");

        Assert.True(await connection.WaitForCloseAsync(TimeSpan.FromSeconds(2)));
        Assert.Null(await connection.ReceiveInvocationAsync("Init", TimeSpan.FromMilliseconds(100)));
    }

    [Theory]
    [InlineData("-1", "read")]
    [InlineData("0", "admin")]
    public async Task ConnectionInitialization_WithInvalidParameters_ClosesWithoutDocumentMaterial(
        string version,
        string mode)
    {
        var documents = await CreateDocumentsAsync();
        var path = DocumentPath(documents.OrganizationADocumentId, version, mode);
        await using var connection = await SignalRTestConnection.ConnectAsync(
            _factory,
            _authorization.OrganizationAUser,
            path);

        Assert.True(await connection.WaitForCloseAsync(TimeSpan.FromSeconds(2)));
        Assert.Null(await connection.ReceiveInvocationAsync("Init", TimeSpan.FromMilliseconds(100)));
    }

    [Fact]
    public async Task ConnectionInitialization_WithInvalidDocumentId_ClosesWithoutDocumentMaterial()
    {
        await using var connection = await SignalRTestConnection.ConnectAsync(
            _factory,
            _authorization.OrganizationAUser,
            "/hub/doc?docId=invalid&version=0&mode=read");

        Assert.True(await connection.WaitForCloseAsync(TimeSpan.FromSeconds(2)));
        Assert.Null(await connection.ReceiveInvocationAsync("Init", TimeSpan.FromMilliseconds(100)));
    }

    [Fact]
    public async Task HubMethods_WithMatchingClaim_ReadSubscribeAndCommitSuccessfully()
    {
        var documents = await CreateDocumentsAsync();
        await using var connection = await ConnectToDocumentAsync(
            _authorization.OrganizationAUser,
            documents.OrganizationADocumentId,
            mode: "write");
        Assert.NotNull(await connection.ReceiveInvocationAsync("Init", TimeSpan.FromSeconds(2)));

        AssertCompletionSucceeded(await connection.InvokeAsync("Subscribe", documents.OrganizationADocumentId));
        var init = await connection.InvokeAsync("Init", documents.OrganizationADocumentId, 0, "write");
        AssertCompletionSucceeded(init);
        Assert.Equal("organization-a", ReadMaterialMarker(init.GetProperty("result")));
        var sync = await connection.InvokeAsync("Sync", documents.OrganizationADocumentId, 0);
        AssertCompletionSucceeded(sync);
        Assert.Empty(sync.GetProperty("result").EnumerateArray());

        var commitRef = $"authorized-{Guid.NewGuid():N}";
        var commit = new CommitDto {
            DocId = documents.OrganizationADocumentId,
            Version = 0,
            Ref = commitRef,
            Steps = JsonSerializer.SerializeToElement(Array.Empty<object>()),
        };
        AssertCompletionSucceeded(await connection.InvokeAsync("Commit", commit));
        var broadcast = await connection.ReceiveInvocationAsync("Commit", TimeSpan.FromSeconds(2));
        Assert.NotNull(broadcast);
        Assert.Equal(commitRef, broadcast.Value.GetProperty("arguments")[0][0].GetProperty("ref").GetString());

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        Assert.True(await db.DocCommits.AnyAsync(candidate =>
            candidate.DocId == documents.OrganizationADocumentId && candidate.Ref == commitRef));
    }

    [Fact]
    public async Task WorkflowStepCommit_DocumentPageRejectsAndRunbookAccepts()
    {
        var document = await AuthorizationTestPages.CreateAsync(
            _factory,
            _authorization,
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser,
            "document commit boundary",
            isRunbook: false);
        var runbook = await AuthorizationTestPages.CreateAsync(
            _factory,
            _authorization,
            _authorization.OrganizationAId,
            _authorization.OrganizationAUser,
            "runbook commit boundary",
            isRunbook: true);

        await using var documentConnection = await ConnectToDocumentAsync(
            _authorization.OrganizationAUser,
            document.DocId,
            mode: "write");
        Assert.NotNull(await documentConnection.ReceiveInvocationAsync("Init", TimeSpan.FromSeconds(2)));
        var documentCommit = CreateWorkflowStepCommit(document.DocId, $"document-{Guid.NewGuid():N}");
        var rejected = await documentConnection.InvokeAsync("Commit", documentCommit);
        Assert.Contains("Documents cannot contain workflow steps", rejected.GetProperty("error").GetString());

        await using var runbookConnection = await ConnectToDocumentAsync(
            _authorization.OrganizationAUser,
            runbook.DocId,
            mode: "write");
        Assert.NotNull(await runbookConnection.ReceiveInvocationAsync("Init", TimeSpan.FromSeconds(2)));
        var runbookCommit = CreateWorkflowStepCommit(runbook.DocId, $"runbook-{Guid.NewGuid():N}");
        AssertCompletionSucceeded(await runbookConnection.InvokeAsync("Commit", runbookCommit));

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        Assert.False(await db.DocCommits.AnyAsync(candidate => candidate.Ref == documentCommit.Ref));
        Assert.True(await db.DocCommits.AnyAsync(candidate => candidate.Ref == runbookCommit.Ref));
    }

    [Fact]
    public async Task HubMethods_WithoutMatchingClaim_DenyWithoutReadsWritesOrGroupMembership()
    {
        var documents = await CreateDocumentsAsync();
        await using var deniedConnection = await SignalRTestConnection.ConnectAsync(
            _factory,
            _authorization.OrganizationBUser,
            "/hub/doc");
        await using var authorizedWriter = await ConnectToDocumentAsync(
            _authorization.OrganizationAUser,
            documents.OrganizationADocumentId,
            mode: "write");
        Assert.NotNull(await authorizedWriter.ReceiveInvocationAsync("Init", TimeSpan.FromSeconds(2)));

        AssertResourceUnavailable(await deniedConnection.InvokeAsync(
            "Init",
            documents.OrganizationADocumentId,
            0,
            "read"));
        AssertResourceUnavailable(await deniedConnection.InvokeAsync(
            "Sync",
            documents.OrganizationADocumentId,
            0));
        AssertResourceUnavailable(await deniedConnection.InvokeAsync(
            "Subscribe",
            documents.OrganizationADocumentId));

        var commitRef = $"denied-{Guid.NewGuid():N}";
        AssertResourceUnavailable(await deniedConnection.InvokeAsync("Commit", new CommitDto {
            DocId = documents.OrganizationADocumentId,
            Version = 0,
            Ref = commitRef,
            Steps = JsonSerializer.SerializeToElement(Array.Empty<object>()),
        }));

        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
            Assert.False(await db.DocCommits.AnyAsync(candidate => candidate.Ref == commitRef));

            var hub = scope.ServiceProvider.GetRequiredService<IHubContext<DocHub, IDocClient>>();
            await hub.Clients.Group($"read:{documents.OrganizationADocumentId}").Init(new DocMaterial {
                Schema = "v0",
                Version = 0,
                BaseDoc = CreateDocumentJson("group-broadcast"),
                Commits = [],
            });
        }

        Assert.Null(await deniedConnection.ReceiveInvocationAsync("Init", TimeSpan.FromMilliseconds(250)));
        Assert.Null(await authorizedWriter.ReceiveInvocationAsync("Commit", TimeSpan.FromMilliseconds(250)));
    }

    [Theory]
    [InlineData("Init")]
    [InlineData("Sync")]
    [InlineData("Commit")]
    public async Task HubMethods_WithInvalidVersion_ReturnStableError(string target)
    {
        var documents = await CreateDocumentsAsync();
        await using var connection = await SignalRTestConnection.ConnectAsync(
            _factory,
            _authorization.OrganizationAUser,
            "/hub/doc");
        object?[] arguments = target switch
        {
            "Init" => [documents.OrganizationADocumentId, -1, "read"],
            "Sync" => [documents.OrganizationADocumentId, -1],
            _ => [new CommitDto {
                DocId = documents.OrganizationADocumentId,
                Version = -1,
                Ref = $"invalid-{Guid.NewGuid():N}",
                Steps = JsonSerializer.SerializeToElement(Array.Empty<object>()),
            }],
        };

        AssertResourceUnavailable(await connection.InvokeAsync(target, arguments));
    }

    [Fact]
    public async Task HubMethods_WithInvalidDocumentOrMode_ReturnStableError()
    {
        var documents = await CreateDocumentsAsync();
        await using var connection = await SignalRTestConnection.ConnectAsync(
            _factory,
            _authorization.OrganizationAUser,
            "/hub/doc");

        AssertResourceUnavailable(await connection.InvokeAsync("Subscribe", Guid.Empty));
        AssertResourceUnavailable(await connection.InvokeAsync(
            "Init",
            documents.OrganizationADocumentId,
            0,
            "admin"));
    }

    [Fact]
    public async Task Presence_WriteSessions_RelayServerIdentityAndRemoveDisconnectedSession()
    {
        var documents = await CreateDocumentsAsync();
        await using var first = await ConnectToDocumentAsync(
            _authorization.OrganizationAUser, documents.OrganizationADocumentId, "write");
        Assert.NotNull(await first.ReceiveInvocationAsync("Init", TimeSpan.FromSeconds(2)));
        var firstId = (await first.ReceiveInvocationAsync("PresenceReady", TimeSpan.FromSeconds(2)))!.Value.GetProperty("arguments")[0].GetString();
        var initial = (await first.ReceiveInvocationAsync("PresenceRoster", TimeSpan.FromSeconds(2)))!.Value
            .GetProperty("arguments")[0];
        Assert.Single(initial.GetProperty("participants").EnumerateArray());

        var second = await ConnectToDocumentAsync(
            _authorization.OrganizationAUser, documents.OrganizationADocumentId, "write");
        try
        {
            Assert.NotNull(await second.ReceiveInvocationAsync("Init", TimeSpan.FromSeconds(2)));
            var secondId = (await second.ReceiveInvocationAsync("PresenceReady", TimeSpan.FromSeconds(2)))!.Value.GetProperty("arguments")[0].GetString();
            Assert.NotEqual(firstId, secondId);
            var joined = (await first.ReceiveInvocationAsync("PresenceRoster", TimeSpan.FromSeconds(2)))!.Value
                .GetProperty("arguments")[0];
            Assert.Equal(2, joined.GetProperty("participants").GetArrayLength());
            Assert.All(joined.GetProperty("participants").EnumerateArray(), participant =>
                Assert.Equal(_authorization.OrganizationAUser.Id.ToString(), participant.GetProperty("userId").GetString()));
            Assert.True(joined.GetProperty("revision").GetInt64() > initial.GetProperty("revision").GetInt64());

            AssertResourceUnavailable(await second.InvokeAsync("SendSelection", new PresenceSelection(-1, 1, 1)));
            AssertCompletionSucceeded(await second.InvokeAsync("SendSelection", new PresenceSelection(0, 1, 2)));
            var selection = (await first.ReceiveInvocationAsync("PresenceSelection", TimeSpan.FromSeconds(2)))!.Value
                .GetProperty("arguments")[0];
            Assert.Equal(secondId, selection.GetProperty("sessionId").GetString());
            Assert.Equal(2, selection.GetProperty("selection").GetProperty("head").GetInt32());
            AssertCompletionSucceeded(await second.InvokeAsync("SendSelection", new object?[] { null }));
            var cleared = (await first.ReceiveInvocationAsync("PresenceSelection", TimeSpan.FromSeconds(2)))!.Value;
            Assert.Equal(JsonValueKind.Null, cleared.GetProperty("arguments")[0].GetProperty("selection").ValueKind);
        }
        finally
        {
            await second.DisposeAsync();
        }

        var departed = (await first.ReceiveInvocationAsync("PresenceRoster", TimeSpan.FromSeconds(2)))!.Value
            .GetProperty("arguments")[0];
        Assert.Equal(firstId, Assert.Single(departed.GetProperty("participants").EnumerateArray()).GetProperty("sessionId").GetString());
    }

    [Fact]
    public async Task Presence_ReadAndUnboundConnectionsCannotEnroll_AndDocumentsStayIsolated()
    {
        var documents = await CreateDocumentsAsync();
        await using var reader = await ConnectToDocumentAsync(
            _authorization.OrganizationAUser, documents.OrganizationADocumentId, "read");
        Assert.NotNull(await reader.ReceiveInvocationAsync("Init", TimeSpan.FromSeconds(2)));
        AssertCompletionSucceeded(await reader.InvokeAsync("Init", documents.OrganizationADocumentId, 0, "write"));
        AssertCompletionSucceeded(await reader.InvokeAsync("Subscribe", documents.OrganizationADocumentId));
        AssertResourceUnavailable(await reader.InvokeAsync("SendSelection", new PresenceSelection(0, 1, 1)));

        await using var unbound = await SignalRTestConnection.ConnectAsync(
            _factory, _authorization.OrganizationAUser, "/hub/doc");
        AssertCompletionSucceeded(await unbound.InvokeAsync("Init", documents.OrganizationADocumentId, 0, "write"));
        AssertResourceUnavailable(await unbound.InvokeAsync("SendSelection", new PresenceSelection(0, 1, 1)));

        await using var writer = await ConnectToDocumentAsync(
            _authorization.OrganizationAUser, documents.OrganizationADocumentId, "write");
        await using var otherDocument = await ConnectToDocumentAsync(
            _authorization.OrganizationBUser, documents.OrganizationBDocumentId, "write");
        Assert.NotNull(await writer.ReceiveInvocationAsync("Init", TimeSpan.FromSeconds(2)));
        Assert.NotNull(await otherDocument.ReceiveInvocationAsync("Init", TimeSpan.FromSeconds(2)));
        Assert.NotNull(await writer.ReceiveInvocationAsync("PresenceReady", TimeSpan.FromSeconds(2)));
        Assert.NotNull(await otherDocument.ReceiveInvocationAsync("PresenceReady", TimeSpan.FromSeconds(2)));
        var roster = (await otherDocument.ReceiveInvocationAsync("PresenceRoster", TimeSpan.FromSeconds(2)))!.Value
            .GetProperty("arguments")[0];
        Assert.Equal(_authorization.OrganizationBUser.Id.ToString(),
            Assert.Single(roster.GetProperty("participants").EnumerateArray()).GetProperty("userId").GetString());
        AssertCompletionSucceeded(await writer.InvokeAsync("SendSelection", new PresenceSelection(0, 1, 1)));
        Assert.Null(await otherDocument.ReceiveInvocationAsync("PresenceSelection", TimeSpan.FromMilliseconds(150)));
        Assert.Null(await reader.ReceiveInvocationAsync("PresenceRoster", TimeSpan.FromMilliseconds(150)));
    }

    private Task<SignalRTestConnection> ConnectToDocumentAsync(
        AuthorizationTestUser user,
        Guid documentId,
        string mode) =>
        SignalRTestConnection.ConnectAsync(_factory, user, DocumentPath(documentId, "0", mode));

    private static string DocumentPath(Guid documentId, string version, string mode) =>
        $"/hub/doc?docId={documentId}&version={version}&mode={mode}";

    private static void AssertCompletionSucceeded(JsonElement completion) =>
        Assert.False(completion.TryGetProperty("error", out _));

    private static void AssertResourceUnavailable(JsonElement completion)
    {
        var error = completion.GetProperty("error").GetString();
        Assert.Contains(DocHub.ResourceUnavailableError, error);
    }

    private static string ReadMaterialMarker(JsonElement message)
    {
        var material = message.TryGetProperty("arguments", out var arguments)
            ? arguments[0]
            : message;
        return material.GetProperty("baseDoc").GetProperty("marker").GetString()!;
    }

    private async Task<TestDocuments> CreateDocumentsAsync()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var workspaceIds = await db.Workspaces
            .Where(workspace => workspace.IsDefault &&
                (workspace.OrgId == _authorization.OrganizationAId ||
                 workspace.OrgId == _authorization.OrganizationBId))
            .ToDictionaryAsync(workspace => workspace.OrgId, workspace => workspace.Id);

        var documentA = CreateDocument(
            _authorization.OrganizationAId,
            workspaceIds[_authorization.OrganizationAId],
            _authorization.OrganizationAUser.Id,
            "organization-a");
        var documentB = CreateDocument(
            _authorization.OrganizationBId,
            workspaceIds[_authorization.OrganizationBId],
            _authorization.OrganizationBUser.Id,
            "organization-b");
        db.Docs.AddRange(documentA.Document, documentB.Document);
        db.DocSnapshots.AddRange(documentA.Snapshot, documentB.Snapshot);
        await db.SaveChangesAsync();
        return new(documentA.Document.Id, documentB.Document.Id);
    }

    private static (Doc Document, DocSnapshot Snapshot) CreateDocument(
        int organizationId,
        int workspaceId,
        Guid authorId,
        string marker)
    {
        var document = new Doc {
            OrgId = organizationId,
            WorkspaceId = workspaceId,
            AuthorId = authorId,
        };
        var snapshot = new DocSnapshot {
            DocId = document.Id,
            Version = 0,
            IsPublished = true,
            DocJson = CreateDocumentJson(marker),
        };
        return (document, snapshot);
    }

    private static JsonElement CreateDocumentJson(string marker) =>
        JsonSerializer.SerializeToElement(new {
            type = "doc",
            marker,
            content = new[] {new {type = "paragraph"}},
        });

    private static CommitDto CreateWorkflowStepCommit(Guid documentId, string commitRef)
    {
        var stepId = Guid.NewGuid();
        return new()
        {
            DocId = documentId,
            Version = 0,
            Ref = commitRef,
            Steps = JsonSerializer.SerializeToElement(new object[]
            {
                new
                {
                    stepType = "replace",
                    from = 0,
                    to = 2,
                    slice = new
                    {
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
                                content = new[] {new {type = "paragraph"}},
                            },
                        },
                        openStart = 0,
                        openEnd = 0,
                    },
                },
            }),
        };
    }

    private record TestDocuments(Guid OrganizationADocumentId, Guid OrganizationBDocumentId);
}
