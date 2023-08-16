using System.Diagnostics;
using System.Security;
using System.Security.Claims;
using System.Text.Json;

using Microsoft.EntityFrameworkCore;

using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.Prose;
using StepWise.Prose.Model;
using StepWise.Prose.Collab;
using StepWise.Prose.Text.Json;
using StepWise.Prose.Transformation;

namespace StepWise.Services;

public class DocService {
    // Create a snapshot after this many commits build up.
    private static readonly int OUTSTANDING_COMMIT_THRESHOLD = 100;
    private readonly StepWiseDbContext _db;
    private readonly ProseMirror _prose;
    private readonly ClaimsPrincipal _user;

    public DocService(
        StepWiseDbContext db,
        ProseMirror prose,
        ClaimsPrincipal user)
    {
        _db = db;
        _prose = prose;
        _user = user;
    }

    public async Task<Doc> CreateDoc(int orgId, Guid userId, int workspaceId) {
        var doc = new Doc {
            UserId = userId,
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
            IsPublished = false,
            DocJson = docJson,
        };

        _db.Docs.Add(doc);
        _db.DocSnapshots.Add(snapshot);

        await _db.SaveChangesAsync();

        return doc;
    }

    public async Task Publish(Guid docId) {
        await using var transaction = await _db.Database.BeginTransactionAsync();
        var dbDoc = await GetLatestDoc(docId);

        if (dbDoc.Commits.Count == 0) dbDoc.Snapshot.IsPublished = true;

        if (dbDoc.Commits.Count > 0 ) {
            var docMaterial = new Prose.DocMaterial {
                Schema = "v0",
                Version = dbDoc.Snapshot.Version,
                BaseDoc = dbDoc.Snapshot.DocJson,
                Commits = dbDoc.Commits.ToList<Prose.ICommit>()
            };

            var mapCommitReq = new SnapshotRequest {
                Schema = "v0",
                DocMaterial = docMaterial,
            };
            var newDocMaterial = _prose.Snapshot(mapCommitReq);

            var snapshot = new DocSnapshot {
                Version = newDocMaterial.Version,
                DocId = dbDoc.Id,
                IsPublished = true,
                DocJson = newDocMaterial.BaseDoc
            };
            dbDoc.Snapshots.Add(snapshot);
        }

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task Publish2(Guid docId) {
        var watch = Stopwatch.StartNew();
        await using var transaction = await _db.Database.BeginTransactionAsync();
        var dbDoc = await GetLatestDoc(docId);

        Console.WriteLine(dbDoc.Dump());

        if (dbDoc.Commits.Count == 0) dbDoc.Snapshot.IsPublished = true;

        if (dbDoc.Commits.Count > 0 ) {
            var schema = _prose.Schemas["v0"];
            var doc = Node.FromJSON(schema, NodeDto.FromJson(dbDoc.Snapshot.DocJson));

            var steps = dbDoc.Commits.SelectMany(c =>
                c.Steps.EnumerateArray()
                    .Select(s => Prose.Transformation.StepDto.FromJson(s))
                    .Select(s => Prose.Transformation.Step.FromJSON(schema, s!))
                    .ToList());

            var tr = new Transform(doc);
            foreach (var step in steps) {
                tr.MaybeStep(step);
            }

            var snapshot = new DocSnapshot {
                Version = dbDoc.Version,
                DocId = dbDoc.Id,
                IsPublished = true,
                DocJson = tr.Doc.ToJSON().ToJsonElement()
            };
            dbDoc.Snapshots.Add(snapshot);
        }

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
        // watch.Stop();
        Console.WriteLine($"Publish timexs {watch.Elapsed.TotalMicroseconds}us");
    }

    public async Task<Schema> GetSchemaAsync(string schemaName) {
        return _prose.Schemas[schemaName];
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

    public async Task<Prose.DocMaterial> GetDocMaterial(Guid docId, bool published = false) {
        var doc = published switch {
            true => await GetPublishedDoc(docId),
            false => await GetLatestDoc(docId)
        };

        return new Prose.DocMaterial {
            Schema = "v0",
            Version = doc.Snapshot.Version,
            BaseDoc = doc.Snapshot.DocJson,
            Commits = doc.Commits.ToList<Prose.ICommit>()
        };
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

        var mapCommitToProseCommit = (CommitDto commit) => new Prose.Commit {
            Version = commit.Version,
            Ref = commit.Ref,
            Steps = commit.Steps
        };

        var mapDocCommitToProseCommit = (List<DocCommit> commits) => commits.Select(c => {
            return new StepWise.Prose.Commit {
                Version = c.Version,
                Ref = c.Ref,
                Steps = c.Steps
            };
        }).ToList();

        var docMaterial = new Prose.DocMaterial {
            Schema = "v0",
            Version = dbDoc.Snapshot.Version,
            BaseDoc = dbDoc.Snapshot.DocJson,
            Commits = dbDoc.Commits.ToList<Prose.ICommit>()
        };

        var shouldSnapshot = dbDoc.Commits.Count > OUTSTANDING_COMMIT_THRESHOLD;
        var mapCommitReq = new MapCommitRequest {
            Version = docMaterial.Commits.LastOrDefault()?.Version ?? docMaterial.Version,
            DocMaterial = docMaterial,
            Commits = mapDocCommitToProseCommit(mapCommits),
            Commit = mapCommitToProseCommit(dto),
            ReturnNewDoc = shouldSnapshot
        };
        var (mappedCommit, newDoc) = _prose.MapCommit(mapCommitReq);

        Console.WriteLine($"Map commit timexs {watch.Elapsed.TotalMicroseconds}us");

        if (newDoc is not null) {
            var snapshot = new DocSnapshot {
                Version = newDoc.Version,
                DocId = dbDoc.Id,
                IsPublished = false,
                DocJson = newDoc.BaseDoc
            };
            _db.Add(snapshot);
        }

        var commit = new DocCommit {
            DocId = dto.DocId,
            UserId = userId,
            Version = mappedCommit.Version,
            Ref = mappedCommit.Ref,
            Steps = mappedCommit.Steps,
        };
        dbDoc.Commits.Add(commit);

        await _db.SaveChangesAsync();
        Console.WriteLine($"DB save timexs {watch.Elapsed.TotalMicroseconds}us");
        await transaction.CommitAsync();
        Console.WriteLine($"DB commit timexs {watch.Elapsed.TotalMicroseconds}us");

        watch.Stop();
        Console.WriteLine($"Elapsed timexs {watch.Elapsed.TotalMicroseconds}us");

        return mappedCommit;
    }

    public async Task<Prose.ICommit> Commit2(CommitDto dto, Guid userId) {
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
                .Select(s => Prose.Transformation.StepDto.FromJson(s))
                .Select(s => Prose.Transformation.Step.FromJSON(schema, s!))
                .ToList()
        );

        var mapDocCommitToCollabCommit = (List<DocCommit> commits) => commits.Select(c => {
            return new Prose.Collab.Commit (
                c.Version,
                c.Ref,
                c.Steps.EnumerateArray()
                    .Select(s => Prose.Transformation.StepDto.FromJson(s))
                    .Select(s => Prose.Transformation.Step.FromJSON(schema, s!))
                    .ToList()
            );
        }).ToList();

        var docMaterial = new Prose.Collab.DocMaterial {
            Version = dbDoc.Commits.LastOrDefault()?.Version ?? dbDoc.Snapshot.Version,
            BaseDoc = Node.FromJSON(schema, NodeDto.FromJson(dbDoc.Snapshot.DocJson)),
            Commits = mapDocCommitToCollabCommit(dbDoc.Commits).ToList<Prose.Collab.ICommit>()
        };

        var shouldSnapshot = dbDoc.Commits.Count > OUTSTANDING_COMMIT_THRESHOLD;
        // var mapCommitReq = new MapCommitRequest {
        //     Version = docMaterial.Commits.LastOrDefault()?.Version ?? docMaterial.Version,
        //     DocMaterial = docMaterial,
        //     Commits = mapDocCommitToProseCommit(mapCommits),
        //     Commit = mapCommitToProseCommit(dto),
        //     ReturnNewDoc = shouldSnapshot
        // };

        var (newDoc, mappedCommit) = Collab.ApplyCommit(
            docMaterial,
            mapDocCommitToCollabCommit(mapCommits),
            mapCommitToCollabCommit(dto)
        );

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
            UserId = userId,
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
}