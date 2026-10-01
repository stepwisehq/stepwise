using System.Diagnostics;
using System.Security.Claims;
using System.Text.Json;

using Microsoft.EntityFrameworkCore;

using StepWise.Data.Extensions;
using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.Prose;
using StepWise.Prose.Model;
using StepWise.Prose.Collab;
using StepWise.Prose.Text.Json;
using StepWise.Prose.Transformation;

namespace StepWise.Services;

public class DocService(
        StepWiseDbContext db,
        ProseMirror prose,
        ClaimsPrincipal user)
{
    public const string WorkflowStepError = "Documents cannot contain workflow steps.";

    // Create a snapshot after this many commits build up.
    private static readonly int OUTSTANDING_COMMIT_THRESHOLD = 100;
    private readonly StepWiseDbContext _db = db;
    private readonly ProseMirror _prose = prose;
    private readonly ClaimsPrincipal _user = user;

    public async Task<Doc> CreateDoc(int orgId, Guid userId, int workspaceId) {
        var doc = new Doc {
            AuthorId = userId,
            OrgId = orgId,
            WorkspaceId = workspaceId,
        };

        var docJson = JsonSerializer.SerializeToElement(new {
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

        _db.Docs.Add(doc);
        _db.DocSnapshots.Add(snapshot);

        await _db.SaveChangesAsync();

        return doc;
    }

    public Task<Doc> Publish(Guid docId, CancellationToken cancellationToken = default) =>
        CaptureSnapshot(docId, markPublished: true, cancellationToken);

    public async Task<Doc> CaptureSnapshot(
        Guid docId,
        bool markPublished = false,
        CancellationToken cancellationToken = default) {
        await using var transaction = await _db.Database.UseExistingOrNewTransaction();
        var dbDoc = await GetLatestDoc(docId);

        if (dbDoc.Commits.Count == 0 && markPublished) dbDoc.Snapshot.IsPublished = true;

        if (dbDoc.Commits.Count > 0 ) {
            var schema = _prose.Schemas["v0"];
            dbDoc.MakeSnapshot(schema, markPublished);
        }

        await _db.SaveChangesAsync(cancellationToken);
        await (transaction?.CommitAsync(cancellationToken) ?? Task.CompletedTask);
        return dbDoc;
    }

    public Task<Schema> GetSchemaAsync(string schemaName) {
        return Task.FromResult(_prose.Schemas[schemaName]);
    }

    public async Task<Doc> GetPublishedDoc(Guid docId) {
        var doc = await _db.Docs.FindAsync(docId) ?? throw new Exception("Document not found.");
        await _db.Docs.LockContent(doc);

        if (doc is null) throw new Exception("Document not found.");

        var snap = await _db.Entry(doc).Collection(d => d.Snapshots)
            .Query()
            .Where(s => s.IsPublished == true)
            .OrderByDescending(s => s.Version)
            .FirstOrDefaultAsync() ?? throw new Exception("Snapshot not found for document.");

        return doc;
    }

    public async Task<Doc> GetLatestDoc(Guid docId) {
        var doc = await _db.Docs.FindAsync(docId) ?? throw new Exception("Document not found.");
        await _db.Docs.LockContent(doc);

        if (doc is null) throw new Exception("Document not found.");

        var snap = await _db.Entry(doc).Collection(d => d.Snapshots)
            .Query()
            .OrderByDescending(s => s.Version)
            .FirstOrDefaultAsync() ?? throw new Exception("Snapshot not found for document.");

        await _db.Entry(doc).Collection(d => d.Commits)
            .Query()
            .Where(c => c.Version > snap.Version)
            .OrderBy(c => c.Version)
            .ToListAsync();

        return doc;
    }

    public async Task<Doc> GetDoc(Guid docId, int version) {
        var doc = await _db.Docs.FindAsync(docId) ?? throw new Exception("Document not found.");

        if (doc is null) throw new Exception("Document not found.");

        var snap = await _db.Entry(doc).Collection(d => d.Snapshots)
            .Query()
            .Where(s => s.Version <= version)
            .OrderByDescending(s => s.Version)
            .FirstOrDefaultAsync() ?? throw new Exception("Snapshot not found for document.");

        await _db.Entry(doc).Collection(d => d.Commits)
            .Query()
            .Where(c => c.Version > snap.Version && c.Version <= version)
            .OrderBy(c => c.Version)
            .ToListAsync();

        return doc;
    }

    public async Task<Prose.DocMaterial> GetDocMaterial(Guid docId, int? version = null) {
        var doc = version is int exactVersion ? await GetDoc(docId, exactVersion) : await GetLatestDoc(docId);

        return new Prose.DocMaterial {
            Schema = "v0",
            Version = doc.Version,
            BaseDoc = doc.Snapshot.DocJson,
            Commits = doc.Commits.ToList<Prose.ICommit>()
        };
    }

    public async Task<List<DocCommit>> GetCommitsSince(Guid docId, int version) {
        var commits = await _db.DocCommits
            .Where(c => c.DocId == docId && c.Version > version)
            .OrderBy(c => c.Version)
            .ToListAsync();

        return commits;
    }

    public async Task<Prose.ICommit> Commit(CommitDto dto, Guid userId) {
        await using var transaction = await _db.Database.BeginTransactionAsync();

        var watch = Stopwatch.StartNew();

        // This may be a re-submission so we just return the existing commit
        var maybeCommit = await _db.DocCommits
            .AsNoTracking()
            .Where(c => c.Ref == dto.Ref)
            .SingleOrDefaultAsync();
        if (maybeCommit is not null) return maybeCommit;

        Console.WriteLine($"Existing commit check {watch.Elapsed.TotalMicroseconds}us");

        var dbDoc = await GetLatestDoc(dto.DocId);

        Console.WriteLine($"Fetched doc material {watch.Elapsed.TotalMicroseconds}us");

        // Commits since the commit base version we need to map through
        var mapCommits = await (
            from c in _db.DocCommits
            where c.DocId == dto.DocId && c.Version > dto.Version
            orderby c.Version ascending
            select c
        ).AsNoTrackingWithIdentityResolution().ToListAsync();

        Console.WriteLine($"DB load timex {watch.Elapsed.TotalMicroseconds}us");

        var schema = _prose.Schemas["v0"];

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

        var shouldSnapshot = dbDoc.Commits.Count > OUTSTANDING_COMMIT_THRESHOLD;

        var (newDoc, mappedCommit) = Collab.ApplyCommit(
            docMaterial,
            mapDocCommitToCollabCommit(mapCommits),
            mapCommitToCollabCommit(dto)
        );

        if (await _db.Pages.AnyAsync(page => page.DocId == dto.DocId && page.WorkflowId == null))
            ValidateDocumentContent(newDoc.BaseDoc);

        if (shouldSnapshot) {
            var snapshot = new DocSnapshot {
                Version = newDoc.Version,
                DocId = dbDoc.Id,
                IsPublished = false,
                DocJson = newDoc.BaseDoc.ToJSON().ToJsonElement()
            };
            _db.Add(snapshot);
        }

        Console.WriteLine($"Map commit timexs {watch.Elapsed.TotalMicroseconds}us");

        var commit = new DocCommit {
            DocId = dto.DocId,
            AuthorId = userId,
            Version = mappedCommit.Version,
            Ref = mappedCommit.Ref,
            Steps = JsonSerializer.SerializeToElement(mappedCommit.Steps.Select(s => s.ToJSON()), ProseJson.JsonOptions)
        };
        dbDoc.Commits.Add(commit);

        await _db.SaveChangesAsync();
        Console.WriteLine($"DB save timexs {watch.Elapsed.TotalMicroseconds}us");
        await transaction.CommitAsync();
        Console.WriteLine($"DB commit timexs {watch.Elapsed.TotalMicroseconds}us");

        watch.Stop();
        Console.WriteLine($"Elapsed timexs {watch.Elapsed.TotalMicroseconds}us");

        return commit;
    }

    private static void ValidateDocumentContent(Node document) {
        var invalid = false;
        document.Descendants((node, _, _, _) => {
            invalid |= node.Type.Name is "swStep" or "workflowStep";
            return !invalid;
        });
        if (invalid) throw new InvalidOperationException(WorkflowStepError);
    }
}
