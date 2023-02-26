using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Nodes;
using System.Dynamic;
using System.Diagnostics;

using StepWise.Prose;
using StepWise.Data;

namespace StepWise.Hubs;

public interface IDocClient {
    Task Commit(Commit commit);
}

public class DocHub : Hub<IDocClient>
{
    private readonly ILogger _logger;
    private readonly StepWiseDbContext _dbContext;
    private readonly Prose.Prose _prose;

    public DocHub(
        ILogger<DocHub> logger,
        StepWiseDbContext context,
        Prose.Prose prose)
    {
        _logger = logger;
        _dbContext = context;
        _prose = prose;
    }

    public async Task Subscribe(int docId) {
        await Groups.AddToGroupAsync(Context.ConnectionId, docId.ToString());
        _logger.LogCritical("Subscribed user");
    }

    public async Task Commit(DocCommit dto) {
        using var transaction = await _dbContext.Database.BeginTransactionAsync();

        await _dbContext.Database.ExecuteSqlAsync($"SELECT id FROM docs WHERE id = {dto.DocId} FOR UPDATE");

        var watch = Stopwatch.StartNew();

        var commits = await (
            from c in _dbContext.DocCommits
            where c.DocId == dto.DocId && c.Version > dto.Version
            orderby c.Version ascending
            select c
        ).AsNoTracking().ToListAsync();

        var allCommits = await (
            from c in _dbContext.DocCommits
            where c.DocId == dto.DocId
            orderby c.Version ascending
            select c
        ).AsNoTracking().ToListAsync();

        Console.WriteLine($"DB load timex {watch.ElapsedMilliseconds}ms");

        var doc = JsonSerializer.Deserialize<JsonElement>("""
        {
            "type": "doc",
            "content": [
                {
                "type": "paragraph"
                }
            ]
        }
        """);

        var mapCommitToProseCommit = (DocCommit commit) => new StepWise.Prose.Commit {
            Version = commit.Version,
            Ref = commit.Reference,
            Steps = commit.Steps
        };

        var mapDocCommitToProseCommit = (List<DocCommit> commits) => commits.Select(c => {
            return new StepWise.Prose.Commit {
                Version = c.Version,
                Ref = c.Reference,
                Steps = c.Steps
            };
        }).ToList();

        var mappedCommit = _prose.MapCommit(new MapCommitDto {
            Version = allCommits.LastOrDefault()?.Version ?? 0,
            Schema = "test",
            DocMaterial = new DocMaterial {
                BaseDoc = doc,
                Commits = mapDocCommitToProseCommit(allCommits)
            },
            Commits = mapDocCommitToProseCommit(commits),
            Commit = mapCommitToProseCommit(dto)
        });

        Console.WriteLine($"Map commit timex {watch.ElapsedMilliseconds}ms");

        var commit = new DocCommit {
            DocId = dto.DocId,
            Version = mappedCommit.Version,
            Reference = mappedCommit.Ref,
            Steps = mappedCommit.Steps,
        };

        _dbContext.Add(commit);
        await _dbContext.SaveChangesAsync();
        await transaction.CommitAsync();

        Console.WriteLine($"DB save timex {watch.ElapsedMilliseconds}ms");

        await Clients.Group(dto.DocId.ToString()).Commit(mappedCommit);

        Console.WriteLine($"Elapsed timex {watch.ElapsedMilliseconds}ms");
    }

    public async Task<List<DocCommit>> Sync(int docId, int version) {

        var watch = Stopwatch.StartNew();

        var commits = await (
            from c in _dbContext.DocCommits
            where c.DocId == docId && c.Version >= version
            orderby c.Version ascending
            select c
        ).ToListAsync();

        Console.WriteLine($"Loaded {commits.Count}");
        Console.WriteLine($"Elapsed timex {watch.ElapsedMilliseconds}ms");

        return commits.ToList();
    }
}