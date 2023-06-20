using System.Diagnostics;
using System.Security;
using System.Text.Json;

using Microsoft.EntityFrameworkCore;

using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.Prose;

namespace StepWise.Services;

public class DocService {
    private readonly StepWiseDbContext _db;
    private readonly ProseMirror _prose;

    public DocService(
        StepWiseDbContext db,
        ProseMirror prose)
    {
        _db = db;
        _prose = prose;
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

    public async Task<Commit> Commit(CommitDto dto, Guid userId) {
        await using var transaction = await _db.Database.BeginTransactionAsync();

        var watch = Stopwatch.StartNew();

        // Always lock the initial snapshot so we can ensure linear history
        var lockSnapshot = await _db.DocSnapshots.TagWith("ForUpdate")
            .Where(s => s.DocId == dto.DocId)
            .OrderBy(s => s.Version)
            .AsNoTracking()
            .FirstOrDefaultAsync();

        var latestSnapshot = await _db.DocSnapshots
            .Where(s => s.DocId == dto.DocId)
            .OrderByDescending(s => s.Version)
            .AsNoTracking()
            .FirstOrDefaultAsync();

        if (latestSnapshot is null || lockSnapshot is null) throw new Exception("Snapshots not found for document.");

        // Commits since the last snapshot to bring document up-to-date
        var baseCommits = await (
            from c in _db.DocCommits
            where c.DocId == dto.DocId && c.Version > dto.Version
            orderby c.Version ascending
            select c
        ).AsNoTracking().ToListAsync();

        // Commits since the commit base version we need to map through
        var mapCommits = await (
            from c in _db.DocCommits
            where c.DocId == dto.DocId && c.Version > dto.Version
            orderby c.Version ascending
            select c
        ).AsNoTracking().ToListAsync();

        Console.WriteLine($"DB load timex {watch.Elapsed.TotalMicroseconds}us");

        var mapCommitToProseCommit = (CommitDto commit) => new Commit {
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

        var mappedCommit = _prose.MapCommit(new MapCommitDto {
            Version = baseCommits.LastOrDefault()?.Version ?? 0,
            Schema = "v0",
            DocMaterial = new DocMaterial {
                Version = latestSnapshot.Version,
                BaseDoc = latestSnapshot.DocJson,
                Commits = mapDocCommitToProseCommit(baseCommits)
            },
            Commits = mapDocCommitToProseCommit(mapCommits),
            Commit = mapCommitToProseCommit(dto)
        });

        Console.WriteLine($"Map commit timexs {watch.Elapsed.TotalMicroseconds}us");

        var commit = new DocCommit {
            DocId = dto.DocId,
            UserId = userId,
            Version = mappedCommit.Version,
            Ref = mappedCommit.Ref,
            Steps = mappedCommit.Steps,
        };

        _db.Add(commit);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        Console.WriteLine($"DB save timexs {watch.Elapsed.TotalMicroseconds}us");

        // await Clients.Group(dto.DocId.ToString()).Commit(new List<ICommit> {mappedCommit});

        return mappedCommit;

        watch.Stop();
        Console.WriteLine($"Elapsed timexs {watch.Elapsed.TotalMicroseconds}us");
    }
}