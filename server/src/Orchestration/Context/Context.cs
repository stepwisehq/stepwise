using System.Text.Json;
using System.Text.Json.Nodes;
using Json.Path;
using Json.Pointer;


namespace StepWise.Orchestration;


public record StepContextSet {
    public RunContext?
    Run { get; init; }
    public StepContext?
    Step { get; init; }
    public JsonNode?
    Input { get; init; }
    public JsonNode?
    Output { get; init; }
    public Dictionary<string, string?>
    Secrets { get; init; } = [];
    public Dictionary<string, string?>
    Vars { get; init; } = [];
    public JsonNode? ToJsonNode() => JsonSerializer.SerializeToNode(this, JsonSettings.JsonOptions);
}

public record RunContext {
    public required Guid
    Id { get; init; }
    public required Guid
    AuthorId { get; init; }
    public required DateTime
    StartedAt { get; init; }
}

public record StepContext {
    public required string
    Name { get; init; }
    public required DateTime
    StartedAt { get; init; }
}

public static class JsonPointerExtensions {
    public static void InsertNodeAt(this JsonNode container, JsonPointer ptr, JsonNode? node) {
        var ptrSegments = ptr.Segments;

        if (ptrSegments is { Length: 0 })
            throw new Exception("Unable to insert node at root.");

        var key = ptrSegments[^1].Value;
        var containerPtr = JsonPointer.Create(ptrSegments[..^1]);

        var found = containerPtr.TryEvaluate(container, out var baseNode);
        if (!found) throw new Exception("Could not locate path base.");

        if (baseNode is JsonArray baseArray) {
            if (int.TryParse(key, out int index))
                baseArray[index] = node;
            else
                throw new Exception("Can't index array with string.");
        }
        else if (baseNode is JsonObject baseObject) {
            baseObject[key] = node;
        }
        else {
            throw new Exception($"Unable to insert into {baseNode?.GetType()}");
        }
    }

    public static JsonNode? ToJsonNode(this NodeList nodes) =>
        nodes switch {
            { Count: 0 } => null,
            { Count: 1 } => nodes[0].Value,
            { Count: > 1} => nodes.Select(n => n.Value).ToJsonArray()
        };
}