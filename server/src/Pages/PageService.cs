using System.Security.Claims;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using StepWise.Authorization;
using StepWise.Data.Extensions;
using StepWise.Data.Interceptors;
using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.Json.Extensions;
using StepWise.Orchestration;
using StepWise.Prose.Model;
using StepWise.Search;
using StepWise.Server;

namespace StepWise.Services;

public class PageService(
    IUserAccessor user,
    IAuthorizationService auth,
    DocService docs,
    StepWiseDbContext db,
    OrchestrationService orchestration,
    SemanticChunker semanticChunker,
    NomicEmbeddingProfile semanticProvider,
    OpenAiEmbeddingClient semanticClient,
    PageSearchService pageSearch) {
    private ClaimsPrincipal User => user.User;

    public async Task<PagePublication> Publish(Page page, Guid actorId, CancellationToken cancellationToken = default) {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var lockedPage = await db.Pages
            .TagWith(UpdateTags.ForUpdate)
            .SingleAsync(candidate => candidate.Id == page.Id && candidate.OrgId == page.OrgId, cancellationToken);
        await db.Entry(lockedPage).Reference(candidate => candidate.Doc).LoadAsync(cancellationToken);
        if (lockedPage.WorkflowId is not null)
            await db.Entry(lockedPage).Reference(candidate => candidate.Workflow).LoadAsync(cancellationToken);

        ValidateAssociations(lockedPage);
        var doc = await docs.CaptureSnapshot(lockedPage.DocId, cancellationToken: cancellationToken);
        var document = doc.MakeDoc(await docs.GetSchemaAsync("v0"));
        ValidatePageContent(lockedPage, document);

        WorkflowRevision? workflowRevision = null;
        if (lockedPage.WorkflowId is Guid workflowId) {
            workflowRevision = await orchestration.CreateWorkflowRevision(
                lockedPage.OrgId,
                workflowId,
                actorId,
                CompileWorkflow(document),
                cancellationToken: cancellationToken);
        }

        var publication = new PagePublication {
            OrgId = lockedPage.OrgId,
            Page = lockedPage,
            PageId = lockedPage.Id,
            DocId = doc.Snapshot.DocId,
            DocVersion = doc.Snapshot.Version,
            DocSnapshot = doc.Snapshot,
            WorkflowId = workflowRevision?.WorkflowId,
            WorkflowRevision = workflowRevision?.Revision,
            Workflow = workflowRevision,
            PublishedById = actorId,
        };

        db.PagePublications.Add(publication);
        await db.SaveChangesAsync(cancellationToken);
        lockedPage.CurrentPublicationId = publication.Id;
        lockedPage.CurrentPublication = publication;
        await db.SaveChangesAsync(cancellationToken);
        await IndexPage(lockedPage, document, doc.Snapshot, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return publication;
    }

    public async Task<RunbookExecution> Execute(Page page, CancellationToken cancellationToken = default) {
        var publication = await db.PagePublications.SingleOrDefaultAsync(candidate =>
            candidate.PageId == page.Id && candidate.Id == page.CurrentPublicationId, cancellationToken)
            ?? throw new InvalidOperationException("Runbook has not been published.");

        if (publication.WorkflowId is not Guid workflowId || publication.WorkflowRevision is not int workflowRevision)
            throw new InvalidOperationException("Documents cannot be executed.");

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var execution = await orchestration.CreateExecution(page.OrgId, workflowId, workflowRevision, cancellationToken)
            ?? throw new InvalidOperationException("Published workflow revision not found.");

        var runbookExecution = new RunbookExecution {
            OrgId = page.OrgId,
            Page = page,
            PageId = page.Id,
            Publication = publication,
            PublicationId = publication.Id,
            Run = execution,
        };
        db.RunbookExecutions.Add(runbookExecution);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return runbookExecution;
    }

    public async Task Delete(Page page, CancellationToken cancellationToken = default) {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var embedding = await db.SemanticEmbeddings
            .SingleOrDefaultAsync(candidate => candidate.DocumentId == page.DocId, cancellationToken);
        if (embedding is not null) db.SemanticEmbeddings.Remove(embedding);

        await db.RunbookExecutions
            .Where(execution => execution.PageId == page.Id)
            .ExecuteDeleteAsync(cancellationToken);
        page.CurrentPublication = null;
        page.CurrentPublicationId = null;
        await db.SaveChangesAsync(cancellationToken);
        db.Pages.Remove(page);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task IndexPage(
        Page page,
        Node? document = null,
        DocSnapshot? snapshot = null,
        CancellationToken cancellationToken = default) {
        await using var transaction = await db.Database.UseExistingOrNewTransaction();
        var owner = await db.Docs
            .Where(doc => doc.Id == page.DocId)
            .Select(doc => new { doc.OrgId, doc.WorkspaceId })
            .SingleAsync(cancellationToken);

        string? text = null;
        List<Guid>? contributors = null;
        SemanticEmbedding? semanticEmbedding = null;
        if (document is not null) {
            if (snapshot is null) throw new ArgumentNullException(nameof(snapshot));
            text = document.TextBetween(0, document.NodeSize - 2, "\n");
            contributors = snapshot.ContributorIds;
            var chunks = semanticChunker.Chunk(document);
            var embeddings = await semanticClient.EmbedDocumentsAsync(
                chunks.Select(chunk => semanticProvider.PrepareDocumentInput(chunk.Text)).ToList(), cancellationToken);
            var embeddingId = Guid.NewGuid();
            semanticEmbedding = new() {
                Id = embeddingId,
                OrgId = owner.OrgId,
                WorkspaceId = owner.WorkspaceId,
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

        var fts = new PageFts {
            Name = page.Name,
            OrgId = page.OrgId,
            WorkspaceId = page.WorkspaceId,
            AuthorId = page.AuthorId,
            PageId = page.Id,
            DocString = text ?? "",
            ContributorIds = contributors ?? [],
            IndexedDocVersion = snapshot?.Version,
            IsRunbook = page.WorkflowId is not null,
            PageCreatedAt = page.CreatedAt,
            PageUpdatedAt = page.UpdatedAt,
        };
        var indexedDocVersion = snapshot?.Version;

        await db.PageFts.Upsert(fts).On(row => row.PageId).WhenMatched(row => new PageFts {
            Name = fts.Name,
            OrgId = fts.OrgId,
            WorkspaceId = fts.WorkspaceId,
            AuthorId = fts.AuthorId,
            PageId = fts.PageId,
            DocString = text ?? row.DocString,
            ContributorIds = contributors ?? row.ContributorIds,
            IndexedDocVersion = indexedDocVersion ?? row.IndexedDocVersion,
            IsRunbook = fts.IsRunbook,
            PageCreatedAt = fts.PageCreatedAt,
            PageUpdatedAt = fts.PageUpdatedAt,
        }).RunAsync(cancellationToken);

        if (semanticEmbedding is not null) {
            await db.SemanticEmbeddings.Where(candidate => candidate.DocumentId == page.DocId).ExecuteDeleteAsync(cancellationToken);
            db.SemanticEmbeddings.Add(semanticEmbedding);
        } else {
            await db.SemanticEmbeddings.Where(candidate => candidate.DocumentId == page.DocId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(candidate => candidate.OrgId, owner.OrgId)
                    .SetProperty(candidate => candidate.WorkspaceId, owner.WorkspaceId), cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);
        await (transaction?.CommitAsync(cancellationToken) ?? Task.CompletedTask);
    }

    public async Task<List<PageFtsDto>> Search(int orgId, string search, CancellationToken cancellationToken = default) {
        if (string.IsNullOrWhiteSpace(search)) return [];
        if (!(await auth.AuthorizeAsync(User, new OrgKey(orgId), PageOperations.List)).Succeeded)
            throw new UnauthorizedAccessException();
        return await pageSearch.SearchAsync(orgId, search, cancellationToken);
    }

    private static void ValidateAssociations(Page page) {
        if (page.Doc.OrgId != page.OrgId || page.Doc.WorkspaceId != page.WorkspaceId)
            throw new InvalidOperationException("Page and document scopes do not match.");
        if (page.Workflow is not null && page.Workflow.OrgId != page.OrgId)
            throw new InvalidOperationException("Page and workflow organizations do not match.");
    }

    private static void ValidatePageContent(Page page, Node document) {
        if (page.WorkflowId is not null) return;
        var invalid = false;
        document.Descendants((node, _, _, _) => {
            invalid |= node.Type.Name is "swStep" or "workflowStep";
            return !invalid;
        });
        if (invalid) throw new InvalidOperationException("Documents cannot contain workflow steps.");
    }

    private static WorkflowSpec CompileWorkflow(Node document) {
        List<JsonNode> nodes = [];
        document.Descendants((node, _, _, _) => {
            if (node.Type.Name is not ("swStep" or "workflowStep")) return false;
            if (node.Attrs["step"] is JsonNode step) nodes.Add(step.DeepClone());
            return false;
        });

        nodes.ForEach(node => node["end"] = false);
        if (nodes.LastOrDefault() is { } last) last["end"] = true;
        var names = new List<string>();
        var steps = new Dictionary<string, AbstractStepSpec>();
        foreach (var node in nodes) {
            var name = node["key"]!.ToString();
            names.Add(name);
            steps.Add(name, AbstractStepSpec.FromJson(node.LiftTypeDiscriminator("type")));
        }
        foreach (var step in steps.Values) step.Next = null;
        for (var index = 0; index < names.Count - 1; index++) steps[names[index]].Next = names[index + 1];
        return new() { StartAt = names.FirstOrDefault(), Steps = steps };
    }
}
