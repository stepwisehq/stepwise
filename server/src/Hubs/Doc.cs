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
using StepWise.Services;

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
    private readonly ProseMirror _prose;
    private readonly DocService _docs;

    public DocHub(
        ILogger<DocHub> logger,
        StepWiseDbContext context,
        ProseMirror prose,
        DocService docs,
        UserManager<ApplicationUser> userManager,
        IAuthorizationService authorizationService)
    {
        _logger = logger;
        _dbContext = context;
        _userManager = userManager;
        _docs = docs;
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

        var mappedCommit = await _docs.Commit(dto, userId);

        await Clients.Group(dto.DocId.ToString()).Commit(new List<ICommit> {mappedCommit});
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