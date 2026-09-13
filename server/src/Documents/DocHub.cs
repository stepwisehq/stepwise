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
using System.ComponentModel.DataAnnotations;
using StepWise.Prose.Model;


namespace StepWise.Hubs;

public interface IDocClient {
    Task Commit(List<ICommit> commits);
    Task Init(DocMaterial doc);
}

public record DocMaterialDto {
    [Required]public required int
    Version { get; init; }
    [Required]public required JsonElement
    BaseDoc { get; init; }
    [Required]public required List<ICommit>
    Commits { get; init; }

    public static DocMaterialDto FromEntity(Doc doc) {
        return new DocMaterialDto {
            Version = doc.Version,
            BaseDoc = doc.Snapshot.DocJson,
            Commits = doc.Commits.ToList<Prose.ICommit>(),
        };
    }
}

[Authorize]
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
        var version = (string?)ctx.Request.Query["version"] ?? "0";
        var mode = (string?)ctx.Request.Query["mode"] ?? "read";

        if (docId != string.Empty) {
            var docIdGuid = Guid.Parse(docId);
            await _subscribe(docIdGuid, mode);
        }

        if (version != string.Empty && docId != string.Empty) {
            var docIdGuid = Guid.Parse(docId);
            var versionInt = int.Parse(version);
            await Clients.Client(Context.ConnectionId).Init(await _init(docIdGuid, versionInt, mode));
        }
    }

    public async Task Subscribe(Guid docId) {
        await _subscribe(docId);
    }

    private async Task _subscribe(Guid docId, string mode = "read") {
        var doc = await _dbContext.Docs.FindAsync(docId);
        if (doc is null || Context.User is null) return;

        var authResult = await _authorizationService.AuthorizeAsync(Context.User, doc, DocOperations.Read);
        if (!authResult.Succeeded) return;

        if (mode == "write") await Groups.AddToGroupAsync(Context.ConnectionId, $"write:{docId}");
        if (mode == "read") await Groups.AddToGroupAsync(Context.ConnectionId, $"read:{docId}");
    }

    public async Task Commit(CommitDto dto) {
        var dbDoc = await _dbContext.Docs.FindAsync(dto.DocId);
        if (dbDoc is null || Context.User is null) return;

        var authResult = await _authorizationService.AuthorizeAsync(Context.User, dbDoc, DocOperations.Update);
        if (!authResult.Succeeded) return;

        var userId = Guid.Parse(_userManager.GetUserId(Context.User!)!);

        var mappedCommit = await _docs.Commit(dto, userId);

        await Clients.Group($"write:{dto.DocId}").Commit(new List<ICommit> {mappedCommit});
    }

    public async Task<List<ICommit>> Sync(Guid docId, int version) {
        return await _syncCommits(docId, version);
    }

    public async Task<DocMaterial> Init(Guid docId, int version, string mode = "read") {
        var dbDoc = await _dbContext.Docs.FindAsync(docId);
        if (dbDoc is null || Context.User is null) throw new Exception("Not found");

        var authResult = await _authorizationService.AuthorizeAsync(Context.User, dbDoc, DocOperations.Read);
        if (!authResult.Succeeded) throw new Exception("Unauthorized");

        return await _init(docId, version, mode);
    }
    private async Task<DocMaterial> _init(Guid docId, int version, string mode = "read") {
        var getPublished = mode == "read";
        return await _docs.GetDocMaterial(docId, version, getPublished);
    }

    private async Task<List<ICommit>> _syncCommits(Guid docId, int version) {
        var watch = Stopwatch.StartNew();

        var doc = await _dbContext.Docs.FindAsync(docId);
        if (doc is null || Context.User is null) return [];
        var authResult = await _authorizationService.AuthorizeAsync(Context.User, doc, DocOperations.Read);
        if (!authResult.Succeeded) return [];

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