using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Dynamic;
using System.Diagnostics;

using StepWise.Data;

namespace StepWise.Hubs;

public interface IRunbookClient {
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

public class RunbookHub : Hub<IRunbookClient>
{
    private readonly ILogger _logger;
    private readonly StepWiseDbContext _dbContext;

    public RunbookHub(
        ILogger<RunbookHub> logger,
        StepWiseDbContext context)
    {
        _logger = logger;
        _dbContext = context;
    }

    public async Task Commit(DocCommit commit) {
        _logger.LogInformation(ObjectDumper.Dump(commit));
        commit.Version++;
        _dbContext.Add(commit);
        await _dbContext.SaveChangesAsync();
        await Clients.All.Commit(commit);
    }

    public async Task<List<DocCommit>> Sync(int version) {

        var watch = Stopwatch.StartNew();

        var commits = await (
            from c in _dbContext.RunbookCommits
            where c.Version >= version
            orderby c.Version ascending
            select c
        ).ToListAsync();

        Console.WriteLine($"Elapsed timex {watch.ElapsedMilliseconds}ms");

        return commits.ToList();
    }
}