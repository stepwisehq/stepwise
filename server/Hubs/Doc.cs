using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using System.Dynamic;
using System.Diagnostics;

using StepWise.Data;

namespace StepWise.Hubs;

public interface IDocClient {
    Task Commit(Object commit);
}

public class Commit {
    [JsonPropertyName("version")]
    public int Version { get; set; }

    [JsonPropertyName("ref")]
    public required string Reference { get; set; }

    [JsonPropertyName("steps")]
    public required List<ExpandoObject> Steps { get; set; }
}

public class DocHub : Hub<IDocClient>
{
    private readonly ILogger _logger;
    private readonly StepWiseDbContext _dbContext;

    public DocHub(
        ILogger<DocHub> logger,
        StepWiseDbContext context)
    {
        _logger = logger;
        _dbContext = context;
    }

    public async Task Subscribe(int docId) {
        await Groups.AddToGroupAsync(Context.ConnectionId, docId.ToString());
        _logger.LogCritical("Subscribed user");
    }

    public async Task Commit(DocCommit commit) {
        _logger.LogInformation(ObjectDumper.Dump(commit));
        commit.Version++;
        _dbContext.Add(commit);
        await _dbContext.SaveChangesAsync();
        await Clients.Group(commit.DocId.ToString()).Commit(commit);
    }

    public async Task<List<DocCommit>> Sync(int docId, int version) {

        var watch = Stopwatch.StartNew();

        var commits = await (
            from c in _dbContext.DocCommits
            where c.DocId == docId && c.Version >= version
            orderby c.Version ascending
            select c
        ).ToListAsync();

        Console.WriteLine($"Elapsed timex {watch.ElapsedMilliseconds}ms");

        return commits.ToList();
    }
}