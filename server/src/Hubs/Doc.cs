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

    public async Task Commit(DocCommit commit) {
        try {
            var watch = Stopwatch.StartNew();

            _logger.LogInformation(ObjectDumper.Dump(commit));

            var commits = await (
                from c in _dbContext.DocCommits
                where c.DocId == commit.DocId && c.Version > commit.Version
                orderby c.Version ascending
                select c
            ).ToListAsync();

            var allCommits = await (
                from c in _dbContext.DocCommits
                where c.DocId == commit.DocId
                orderby c.Version ascending
                select c
            ).ToListAsync();

            var doc = JsonNode.Parse("""
            {
                "type": "doc",
                "content": [
                    {
                    "type": "paragraph"
                    }
                ]
            }
            """);

            var mappedCommit = _prose.MapCommit(
                allCommits.LastOrDefault()?.Version ?? 0,
                _prose.Schema,
                new DocMaterial {
                    BaseDoc = doc,
                    Commits = JsonNode.Parse(JsonSerializer.Serialize(allCommits) ?? "[]")
                },
                JsonNode.Parse(JsonSerializer.Serialize(commits, Prose.Prose.JsonOptions)),
                JsonNode.Parse(JsonSerializer.Serialize(commit, Prose.Prose.JsonOptions))
            );

            Console.WriteLine(mappedCommit);

            commit.Version = (int)mappedCommit["version"];
            commit.Steps = JsonSerializer.Deserialize<JsonElement>(mappedCommit["steps"], Prose.Prose.JsonOptions);

            _dbContext.Add(commit);
            await _dbContext.SaveChangesAsync();
            await Clients.Group(commit.DocId.ToString()).Commit(commit);

            Console.WriteLine($"Elapsed timex {watch.ElapsedMilliseconds}ms");
        } catch(Exception e) {
            _logger.LogCritical(e.StackTrace);
            throw;
        }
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