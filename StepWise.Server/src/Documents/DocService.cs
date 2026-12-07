using System.Diagnostics;
using System.Text.Json;

using Microsoft.EntityFrameworkCore;

using StepWise.Data.Extensions;
using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.Documents;
using StepWise.Prose.Model;
using Collab = StepWise.Prose.Collab.Collab;
using Prose = StepWise.Prose;
using StepWise.Prose.Text.Json;
using StepWise.Prose.Transformation;

namespace StepWise.Services;

public class DocService(
        StepWiseDbContext db,
        DocumentSchemas schemas)
{
    public const string WorkflowStepError = "Documents cannot contain workflow steps.";

    // Create a snapshot after this many commits build up.
    private static readonly int OUTSTANDING_COMMIT_THRESHOLD = 100;

    public async Task<Doc> CreateDoc(int orgId, Guid userId, int workspaceId, Node? initialContent = null) {
        var doc = new Doc {
            AuthorId = userId,
            OrgId = orgId,
            WorkspaceId = workspaceId,
        };

        var docJson = initialContent?.ToJSON().ToJsonElement() ?? JsonSerializer.SerializeToElement(new {
            type = "doc",
            content = new[] {
                new { type = "paragraph"}
            }
        });

        var snapshot = new DocSnapshot {
            DocId = doc.Id,
            Version = 0,
            IsPublished = true,
            DocJson = docJson,
        };

        db.Docs.Add(doc);
        db.DocSnapshots.Add(snapshot);

        await db.SaveChangesAsync();

        return doc;
    }

    public Task<Doc> Publish(Guid docId, CancellationToken cancellationToken = default) =>
        CaptureSnapshot(docId, markPublished: true, cancellationToken);

    public async Task<Doc> CaptureSnapshot(
        Guid docId,
        bool markPublished = false,
        CancellationToken cancellationToken = default) {
        var operation = markPublished ? "document.publish" : "document.snapshot";
        var started = Stopwatch.GetTimestamp();
        using var activity = DocumentTelemetry.ActivitySource.StartActivity(operation);
        var outcome = DocumentSnapshotOutcome.Error;

        try {
            Doc dbDoc;

            await using (var transaction = await db.Database.UseExistingOrNewTransaction()) {
                using var loadActivity = DocumentTelemetry.ActivitySource.StartActivity($"{operation}.load");
                dbDoc = await GetLatestDoc(docId);
                loadActivity?.Stop();

                activity?.SetTag("document.snapshot.created", false);
                if (dbDoc.Commits.Count == 0 && markPublished) dbDoc.Snapshot.IsPublished = true;

                if (dbDoc.Commits.Count > 0) {
                    using var snapshotActivity = DocumentTelemetry.ActivitySource.StartActivity($"{operation}.construct");
                    var schema = schemas["v0"];
                    dbDoc.MakeSnapshot(schema, markPublished);
                    activity?.SetTag("document.snapshot.created", true);
                }

                using var persistActivity = DocumentTelemetry.ActivitySource.StartActivity($"{operation}.persist");
                await db.SaveChangesAsync(cancellationToken);
                await (transaction?.CommitAsync(cancellationToken) ?? Task.CompletedTask);
            }

            outcome = DocumentSnapshotOutcome.Success;
            return dbDoc;
        }
        finally {
            DocumentTelemetry.RecordSnapshot(markPublished, outcome, Stopwatch.GetElapsedTime(started), activity);
        }
    }

    public Task<Schema> GetSchemaAsync(string schemaName) {
        return Task.FromResult(schemas[schemaName]);
    }

    public async Task<Doc> GetPublishedDoc(Guid docId) {
        var doc = await db.Docs.FindAsync(docId) ?? throw new Exception("Document not found.");
        await db.Docs.LockContent(doc);

        if (doc is null) throw new Exception("Document not found.");

        var snap = await db.Entry(doc).Collection(d => d.Snapshots)
            .Query()
            .Where(s => s.IsPublished == true)
            .OrderByDescending(s => s.Version)
            .FirstOrDefaultAsync() ?? throw new Exception("Snapshot not found for document.");

        return doc;
    }

    public async Task<Doc> GetLatestDoc(Guid docId) {
        var doc = await db.Docs.FindAsync(docId) ?? throw new Exception("Document not found.");
        await db.Docs.LockContent(doc);

        if (doc is null) throw new Exception("Document not found.");

        var snap = await db.Entry(doc).Collection(d => d.Snapshots)
            .Query()
            .OrderByDescending(s => s.Version)
            .FirstOrDefaultAsync() ?? throw new Exception("Snapshot not found for document.");

        await db.Entry(doc).Collection(d => d.Commits)
            .Query()
            .Where(c => c.Version > snap.Version)
            .OrderBy(c => c.Version)
            .ToListAsync();

        return doc;
    }

    public async Task<Doc> GetDoc(Guid docId, int version) {
        var doc = await db.Docs.FindAsync(docId) ?? throw new Exception("Document not found.");

        if (doc is null) throw new Exception("Document not found.");

        var snap = await db.Entry(doc).Collection(d => d.Snapshots)
            .Query()
            .Where(s => s.Version <= version)
            .OrderByDescending(s => s.Version)
            .FirstOrDefaultAsync() ?? throw new Exception("Snapshot not found for document.");

        await db.Entry(doc).Collection(d => d.Commits)
            .Query()
            .Where(c => c.Version > snap.Version && c.Version <= version)
            .OrderBy(c => c.Version)
            .ToListAsync();

        return doc;
    }

    public async Task<DocMaterial> GetDocMaterial(Guid docId, int? version = null) {
        var doc = version is int exactVersion ? await GetDoc(docId, exactVersion) : await GetLatestDoc(docId);

        return new DocMaterial {
            Schema = "v0",
            Version = doc.Version,
            BaseDoc = doc.Snapshot.DocJson,
            Commits = doc.Commits.ToList<ICommit>()
        };
    }

    public async Task<List<DocCommit>> GetCommitsSince(Guid docId, int version) {
        var commits = await db.DocCommits
            .Where(c => c.DocId == docId && c.Version > version)
            .OrderBy(c => c.Version)
            .ToListAsync();

        return commits;
    }

    public async Task<DocumentCommitResult> Commit(CommitDto dto, Guid userId) {
        // Metrics need a clock even when tracing is disabled or this activity is not sampled.
        var started = Stopwatch.GetTimestamp();
        using var activity = DocumentTelemetry.ActivitySource.StartActivity("document.commit");
        var outcome = DocumentCommitOutcome.Error;
        try {
            var result = await CommitCore(dto, userId);
            outcome = result switch {
                SavedDocumentCommit => DocumentCommitOutcome.Saved,
                DuplicateDocumentCommit => DocumentCommitOutcome.Duplicate,
                RejectedDocumentCommit => DocumentCommitOutcome.Rejected,
            };
            return result;
        }
        finally {
            // Record while the commit activity is current so metric exemplars can reference it.
            DocumentTelemetry.RecordCommit(outcome, Stopwatch.GetElapsedTime(started), activity);
        }
    }

    private async Task<DocumentCommitResult> CommitCore(CommitDto dto, Guid userId) {
        await using var transaction = await db.Database.BeginTransactionAsync();

        Doc dbDoc;
        List<DocCommit> mapCommits;
        using (DocumentTelemetry.ActivitySource.StartActivity("document.commit.load")) {
            // This may be a re-submission so we just return the existing commit
            var maybeCommit = await db.DocCommits
                .AsNoTracking()
                .Where(c => c.Ref == dto.Ref)
                .SingleOrDefaultAsync();
            if (maybeCommit is not null) {
                return new DuplicateDocumentCommit(maybeCommit);
            }

            dbDoc = await GetLatestDoc(dto.DocId);

            // Commits since the commit base version we need to map through
            mapCommits = await (
                from c in db.DocCommits
                where c.DocId == dto.DocId && c.Version > dto.Version
                orderby c.Version ascending
                select c
            ).AsNoTrackingWithIdentityResolution().ToListAsync();
        }

        Prose.Collab.DocMaterial newDoc;
        Prose.Collab.Commit mappedCommit;
        var shouldSnapshot = dbDoc.Commits.Count > OUTSTANDING_COMMIT_THRESHOLD;
        using (DocumentTelemetry.ActivitySource.StartActivity("document.commit.apply")) {
            var schema = schemas["v0"];

            var mapCommitToCollabCommit = (CommitDto commit) => new Prose.Collab.Commit(
                commit.Version,
                commit.Ref,
                commit.Steps.EnumerateArray()
                    .Select(s => StepDto.FromJson(s))
                    .Select(s => Step.FromJSON(schema, s!))
                    .ToList()
            );

            var mapDocCommitToCollabCommit = (List<DocCommit> commits) => commits.Select(c => {
                return new Prose.Collab.Commit (
                    c.Version,
                    c.Ref,
                    c.Steps.EnumerateArray()
                        .Select(s => StepDto.FromJson(s))
                        .Select(s => Step.FromJSON(schema, s!))
                        .ToList()
                );
            }).ToList();

            var docMaterial = new Prose.Collab.DocMaterial {
                Version = dbDoc.Commits.LastOrDefault()?.Version ?? dbDoc.Snapshot.Version,
                BaseDoc = Node.FromJSON(schema, NodeDto.FromJson(dbDoc.Snapshot.DocJson)),
                Commits = mapDocCommitToCollabCommit(dbDoc.Commits).ToList<Prose.Collab.ICommit>()
            };

            (newDoc, mappedCommit) = Collab.ApplyCommit(
                docMaterial,
                mapDocCommitToCollabCommit(mapCommits),
                mapCommitToCollabCommit(dto)
            );

            if (await db.Pages.AnyAsync(page => page.DocId == dto.DocId && page.WorkflowId == null)
                && ValidateDocumentContent(newDoc.BaseDoc) is { } rejection) {
                return rejection;
            }
        }

        using var persistActivity = DocumentTelemetry.ActivitySource.StartActivity("document.commit.persist");
        if (shouldSnapshot) {
            using var snapshotActivity = DocumentTelemetry.ActivitySource.StartActivity("document.commit.snapshot.construct");
            var snapshot = new DocSnapshot {
                Version = newDoc.Version,
                DocId = dbDoc.Id,
                IsPublished = false,
                DocJson = newDoc.BaseDoc.ToJSON().ToJsonElement()
            };
            db.Add(snapshot);
        }

        var commit = new DocCommit {
            DocId = dto.DocId,
            AuthorId = userId,
            Version = mappedCommit.Version,
            Ref = mappedCommit.Ref,
            Steps = JsonSerializer.SerializeToElement(mappedCommit.Steps.Select(s => s.ToJSON()), ProseJson.JsonOptions)
        };
        dbDoc.Commits.Add(commit);

        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return new SavedDocumentCommit(commit);
    }

    private static RejectedDocumentCommit? ValidateDocumentContent(Node document) {
        var invalid = false;
        document.Descendants((node, _, _, _) => {
            invalid |= node.Type.Name is "swStep" or "workflowStep";
            return !invalid;
        });
        return invalid ? new(WorkflowStepError) : null;
    }
}
