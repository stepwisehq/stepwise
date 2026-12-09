using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

using StepWise.Authorization;
using StepWise.Documents;
using StepWise.Signaling;
using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.Services;
using System.ComponentModel.DataAnnotations;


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
            Commits = doc.Commits.ToList<ICommit>(),
        };
    }
}

[Authorize]
public class DocHub : Hub<IDocClient>
{
    public const string ResourceUnavailableError = "Document is unavailable.";

    private readonly ILogger _logger;
    private readonly StepWiseDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IAuthorizationService _authorizationService;
    private readonly DocService _docs;
    private readonly SignalBus _signals;

    public DocHub(
        ILogger<DocHub> logger,
        StepWiseDbContext context,
        DocService docs,
        SignalBus signals,
        UserManager<ApplicationUser> userManager,
        IAuthorizationService authorizationService)
    {
        _logger = logger;
        _dbContext = context;
        _userManager = userManager;
        _docs = docs;
        _signals = signals;
        _authorizationService = authorizationService;
    }

    public override async Task OnConnectedAsync() {
        await base.OnConnectedAsync();
        var ctx = Context.GetHttpContext();

        if (ctx is null) return;

        var docIdValue = (string?)ctx.Request.Query["docId"];
        if (string.IsNullOrWhiteSpace(docIdValue)) return;

        var versionValue = (string?)ctx.Request.Query["version"] ?? "0";
        var mode = (string?)ctx.Request.Query["mode"] ?? "read";

        if (!Guid.TryParse(docIdValue, out var docId) ||
            !int.TryParse(versionValue, out var version)) {
            Context.Abort();
            return;
        }

        try {
            ValidateVersion(version);
            ValidateMode(mode);
            var doc = await AuthorizeDocument(docId, DocOperations.Read);
            var material = await _docs.GetDocMaterial(doc.Id, mode == "read" ? version : null);
            await AddToDocumentGroup(doc.Id, mode);
            await Clients.Caller.Init(material);
        } catch (HubException) {
            Context.Abort();
        }
    }

    public async Task Subscribe(Guid docId) {
        var doc = await AuthorizeDocument(docId, DocOperations.Read);
        await AddToDocumentGroup(doc.Id, "read");
    }

    public async Task Commit(CommitDto dto) {
        ValidateVersion(dto.Version);
        var doc = await AuthorizeDocument(dto.DocId, DocOperations.Update);

        var userId = Guid.Parse(_userManager.GetUserId(Context.User!)!);

        var mappedCommit = await _docs.Commit(dto, userId) switch {
            SavedDocumentCommit saved => saved.Commit,
            DuplicateDocumentCommit duplicate => duplicate.Commit,
            RejectedDocumentCommit rejected => throw new HubException(rejected.Reason),
        };

        _signals.Publish(new DocumentCommitted(doc.Id, mappedCommit.Version));
        await Clients.Group($"write:{doc.Id}").Commit([mappedCommit]);
    }

    public async Task<List<ICommit>> Sync(Guid docId, int version) {
        ValidateVersion(version);
        var doc = await AuthorizeDocument(docId, DocOperations.Read);
        return await SyncCommits(doc.Id, version);
    }

    public async Task<DocMaterial> Init(Guid docId, int version, string mode = "read") {
        ValidateVersion(version);
        ValidateMode(mode);
        var doc = await AuthorizeDocument(docId, DocOperations.Read);
        return await _docs.GetDocMaterial(doc.Id, mode == "read" ? version : null);
    }

    private async Task<Doc> AuthorizeDocument(Guid docId, DocOperationRequirement operation) {
        if (docId == Guid.Empty || Context.User is null) throw ResourceUnavailable();

        var doc = await _dbContext.Docs.FindAsync(docId);
        if (doc is null) throw ResourceUnavailable();

        var authResult = await _authorizationService.AuthorizeAsync(Context.User, doc, operation);
        if (!authResult.Succeeded) throw ResourceUnavailable();

        return doc;
    }

    private async Task AddToDocumentGroup(Guid docId, string mode) {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"{mode}:{docId}");
    }

    private static void ValidateVersion(int version) {
        if (version < 0) throw ResourceUnavailable();
    }

    private static void ValidateMode(string mode) {
        if (mode is not ("read" or "write")) throw ResourceUnavailable();
    }

    private static HubException ResourceUnavailable() => new(ResourceUnavailableError);

    private async Task<List<ICommit>> SyncCommits(Guid docId, int version) {
        return await (
            from c in _dbContext.DocCommits
            where c.DocId == docId && c.Version >= version
            orderby c.Version ascending
            select c
        ).ToListAsync<ICommit>();
    }
}
