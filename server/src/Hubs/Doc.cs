using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using System.Diagnostics;

using StepWise.Authorization;
using StepWise.Prose;
using StepWise.Data.Models;
using StepWise.Dto;

namespace StepWise.Hubs;

public interface IDocClient {
    Task Commit(List<ICommit> commits);
}

public class DocHub : Hub<IDocClient>
{
    private readonly ILogger _logger;
    private readonly StepWiseDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IAuthorizationService _authorizationService;
    private readonly Prose.Prose _prose;

    public DocHub(
        ILogger<DocHub> logger,
        StepWiseDbContext context,
        Prose.Prose prose,
        UserManager<ApplicationUser> userManager,
        IAuthorizationService authorizationService)
    {
        _logger = logger;
        _dbContext = context;
        _userManager = userManager;
        _authorizationService = authorizationService;
        _prose = prose;
    }

    public override async Task OnConnectedAsync() {
        await base.OnConnectedAsync();
        var ctx = Context.GetHttpContext();

        if (ctx is null) { return; }

        var docId = (string?)ctx.Request.Query["docId"] ?? string.Empty;
        var sync = (string?)ctx.Request.Query["sync"] ?? string.Empty;

        if (docId != string.Empty) {
            var docIdInt = int.Parse(docId);
            await _subscribe(docIdInt);
        }

        if (sync != string.Empty && docId != string.Empty) {
            var syncInt = int.Parse(sync);
            var docIdInt = int.Parse(docId);
            var commits = await _syncCommits(docIdInt, syncInt);
            await Clients.Client(Context.ConnectionId).Commit(commits);
        }
    }

    public async Task Subscribe(int docId) {
        await _subscribe(docId);
    }

    private async Task _subscribe(int docId) {
        var doc = await _dbContext.Docs.FindAsync(docId);
        if (doc is null || Context.User is null) return;

        var authResult = await _authorizationService.AuthorizeAsync(Context.User, doc, DocOperations.Read);
        if (!authResult.Succeeded) return;

        await Groups.AddToGroupAsync(Context.ConnectionId, docId.ToString());
        _logger.LogCritical("Subscribed user");
    }

    public async Task Commit(CommitDto dto) {
        var dbDoc = await _dbContext.Docs.FindAsync(dto.DocId);
        if (dbDoc is null || Context.User is null) return;

        var authResult = await _authorizationService.AuthorizeAsync(Context.User, dbDoc, DocOperations.Update);
        if (!authResult.Succeeded) return;

        var userId = Guid.Parse(_userManager.GetUserId(Context.User!)!);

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

        Console.WriteLine($"DB load timex {watch.Elapsed.TotalMicroseconds}us");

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

        var mapCommitToProseCommit = (CommitDto commit) => new StepWise.Prose.Commit {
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
            Version = allCommits.LastOrDefault()?.Version ?? 0,
            Schema = "v0",
            DocMaterial = new DocMaterial {
                BaseDoc = doc,
                Commits = mapDocCommitToProseCommit(allCommits)
            },
            Commits = mapDocCommitToProseCommit(commits),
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

        _dbContext.Add(commit);
        await _dbContext.SaveChangesAsync();
        await transaction.CommitAsync();

        Console.WriteLine($"DB save timexs {watch.Elapsed.TotalMicroseconds}us");

        await Clients.Group(dto.DocId.ToString()).Commit(new List<ICommit> {mappedCommit});

        watch.Stop();

        Console.WriteLine($"Elapsed timexs {watch.Elapsed.TotalMicroseconds}us");
    }

    public async Task<List<ICommit>> Sync(int docId, int version) {
        return await _syncCommits(docId, version);
    }

    private async Task<List<ICommit>> _syncCommits(int docId, int version) {
        var watch = Stopwatch.StartNew();

        var doc = await _dbContext.Docs.FindAsync(docId);
        if (doc is null || Context.User is null) return new List<ICommit>();

        var commits = await (
            from c in _dbContext.DocCommits
            where c.DocId == docId && c.Version >= version
            orderby c.Version ascending
            select c
        ).ToListAsync<ICommit>();

        Console.WriteLine($"Loaded {commits.Count}");
        Console.WriteLine($"Elapsed timex {watch.Elapsed.TotalMicroseconds}us");

        return commits;
    }
}