
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;
using StepWise.Authorization;
using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.Prose.Model;
using StepWise.Search;
using StepWise.Server;
using StepWise.Data.Extensions;

namespace StepWise.Services;

public class RunbookService(
    IUserAccessor user,
    IAuthorizationService auth,
    DocService docs,
    StepWiseDbContext db,
    OrchestrationService orch,
    SemanticChunker semanticChunker,
    SemanticEmbeddingProvider semanticProvider,
    SemanticEmbeddingClient semanticClient) {
    private readonly IAuthorizationService _auth = auth;
    private ClaimsPrincipal User => user.User;
    private readonly DocService _docs = docs;
    private readonly OrchestrationService _orch = orch;
    private readonly StepWiseDbContext _db = db;

    public async Task<RunbookRun> Execute(Runbook runbook) {
        var doc = await _docs.GetPublishedDoc(runbook.DocId);

        await using var tx = _db.Database.BeginTransaction();

        var execution = await _orch.CreateExecution(runbook.OrgId, runbook.WorkflowId);

        var runbookEx = new RunbookRun {
            OrgId = runbook.OrgId,
            Runbook = runbook,
            DocSnapshot = doc.Snapshot,
            Run = execution,
            WorkflowId = execution.Workflow.WorkflowId,
            WorkflowRevision = execution.Workflow.Revision,
        };

        _db.RunbookRuns.Add(runbookEx);

        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        return runbookEx;
    }

    public async Task IndexRunbook(
        Runbook runbook,
        Node? document = null,
        DocSnapshot? snapshot = null,
        CancellationToken cancellationToken = default) {

        await using var transaction = await _db.Database.UseExistingOrNewTransaction();
        var documentOwner = await _db.Docs
            .Where(doc => doc.Id == runbook.DocId)
            .Select(doc => new { doc.OrgId, doc.WorkspaceId })
            .SingleAsync(cancellationToken);

        string? text = null;
        List<Guid>? contributorIds = null;
        SemanticEmbedding? semanticEmbedding = null;

        if (document is not null) {
            if (snapshot is null) throw new ArgumentNullException(nameof(snapshot));
            text = document.TextBetween(0, document.NodeSize - 2, "\n");
            contributorIds = snapshot.ContributorIds;

            var chunks = semanticChunker.Chunk(document);
            var embeddings = await semanticClient.EmbedDocumentsAsync(
                chunks.Select(chunk => semanticProvider.PrepareDocumentInput(chunk.Text)).ToList(),
                cancellationToken);

            var embeddingId = Guid.NewGuid();
            semanticEmbedding = new() {
                Id = embeddingId,
                OrgId = documentOwner.OrgId,
                WorkspaceId = documentOwner.WorkspaceId,
                DocumentId = snapshot.DocId,
                IndexedSnapshotVersion = snapshot.Version,
                Chunks = chunks.Select((chunk, ordinal) => new SemanticEmbeddingChunk {
                    EmbeddingId = embeddingId,
                    Ordinal = ordinal,
                    Text = chunk.Text,
                    FromPosition = chunk.From,
                    ToPosition = chunk.To,
                    Vector = new(embeddings[ordinal]),
                }).ToList(),
            };
        }

        var fts = new RunbookFts {
            Name = runbook.Name,
            OrgId = runbook.OrgId,
            WorkspaceId = runbook.WorkspaceId,
            AuthorId = runbook.AuthorId,
            RunbookId = runbook.Id,
            DocString = text ?? "",
            ContributorIds = contributorIds ?? new(),
            RunbookCreatedAt = runbook.CreatedAt,
            RunbookUpdatedAt = runbook.UpdatedAt,
        };

        await _db.RunbookFts
            .Upsert(fts)
            .On(f => f.RunbookId)
            .WhenMatched(f => new RunbookFts {
                Name = fts.Name,
                OrgId = fts.OrgId,
                WorkspaceId = fts.WorkspaceId,
                AuthorId = fts.AuthorId,
                RunbookId = fts.RunbookId,
                DocString =  text ?? f.DocString,
                ContributorIds = contributorIds ?? f.ContributorIds,
                RunbookCreatedAt = fts.RunbookCreatedAt,
                RunbookUpdatedAt = fts.RunbookUpdatedAt,
            }).RunAsync(cancellationToken);

        if (semanticEmbedding is not null) {
            await _db.SemanticEmbeddings
                .Where(embedding => embedding.DocumentId == runbook.DocId)
                .ExecuteDeleteAsync(cancellationToken);
            _db.SemanticEmbeddings.Add(semanticEmbedding);
        } else {
            await _db.SemanticEmbeddings
                .Where(embedding => embedding.DocumentId == runbook.DocId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(embedding => embedding.OrgId, documentOwner.OrgId)
                    .SetProperty(embedding => embedding.WorkspaceId, documentOwner.WorkspaceId),
                    cancellationToken);
        }

        await _db.SaveChangesAsync(cancellationToken);
        await (transaction?.CommitAsync(cancellationToken) ?? Task.CompletedTask);
    }

    public async Task<List<RunbookFtsDto>> Search(int org, string search) {
        if (string.IsNullOrEmpty(search)) return new List<RunbookFtsDto>();

        var authResult = await _auth.AuthorizeAsync(User, new OrgKey(org), RunbookOperations.List);
        if (!authResult.Succeeded) throw new Exception("Unauthorized");

        if (string.IsNullOrEmpty(search)) return new List<RunbookFtsDto>();

        try {
            var tsquery = (await _db.Database.SqlQuery<NpgsqlTsQuery>($@"
                SELECT (ts_rewrite(
                    (websearch_to_tsquery('english', {search} )::text || ':*')::tsquery,
                    replace('SELECT target,substitute from fts_rewrites WHERE QUERY::tsquery @> target', 'QUERY', quote_literal(websearch_to_tsquery('english', {search} )::text || ':*') )
                ))::tsquery;
            ").ToListAsync()).First();

            Console.WriteLine(tsquery);

            var results = await (
                from r in _db.RunbookFts
                where r.OrgId == org && r.SearchVector.Matches(tsquery)
                select new RunbookFtsDto {
                    OrgId = r.OrgId,
                    WorkspaceId = r.WorkspaceId,
                    Name = r.Name,
                    RunbookId = r.RunbookId,
                    Text = tsquery.GetResultHeadline(r.DocString),
                }).Take(10).ToListAsync();

            return results;
        } catch (PostgresException e) {
            // Syntax error
            if (e.SqlState == "42601")
            return new List<RunbookFtsDto>();
            else throw;
        }
    }
}
