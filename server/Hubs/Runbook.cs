using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Dynamic;

using StepWise.Data;

namespace StepWise.Hubs;

public interface IRunbookClient {
    Task Commit(Object commit);
}

public class Commit {
    [JsonPropertyName("version")]
    public int Version { get; set; }

    [JsonPropertyName("ref")]
    public string Reference { get; set; }

    [JsonPropertyName("steps")]
    public List<ExpandoObject> Steps { get; set; }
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
    public async Task NewMessage(string message) {
        _logger.LogInformation(message);
    }

    public async Task Commit(RunbookCommit commit) {
        _logger.LogInformation(ObjectDumper.Dump(commit));
        commit.Version++;
        _dbContext.Add(commit);
        await _dbContext.SaveChangesAsync();
        await Clients.All.Commit(commit);
    }

    public async Task<List<RunbookCommit>> Sync(int version) {

        var commits = await (
            from c in _dbContext.RunbookCommits
            where c.Version >= version
            orderby c.Version ascending
            select c
        ).ToListAsync();

        return commits.ToList();
    }
}