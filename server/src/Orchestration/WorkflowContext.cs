using System.Text.Json;
using System.Text.Json.Nodes;

using Json.Path;
using Json.Pointer;


namespace StepWise.Orchestration;

public class ExecutionData {
    public int OrgId { get; init; }
    public Guid Id { get; init; }
    public Execution? Execution { get; init; }
    public Guid ExecutionId { get; init; }
    public Guid? InputStepId { get; init; }
    public Guid? OutputStepId { get; init; }

    public JsonElement Data { get; init; }
}

public record WorkflowContext {
    public required ExecutionContext
    Execution { get; init; }
    public required StepContext
    Step { get; init; }
}

public record ExecutionContext {
    public required Guid
    ExecutionId { get; init; }
    public required Guid
    AuthorId { get; init; }
    public required DateTime
    StartedAt { get; init; }
}

public record StepContext {}


public class ContextRenderer {
    public JsonPath InputPath { get; init; } = JsonPath.Parse("$");
    public JsonObject? Parameters { get; init; }
    public JsonObject? Return { get; init; }
    public JsonPath ReturnPath { get; init; } = JsonPath.Parse("$");
    public JsonPath OutputPath { get; init; } = JsonPath.Parse("$");


    public JsonNode? RenderInput(JsonNode? input) {
        var inputMatches = InputPath.Evaluate(input).Matches;

        if (inputMatches is {Count: 0})
            input = null;
        else if (inputMatches is {Count: 1})
            input = inputMatches[0].Value;
        else
            input = inputMatches?.Select(m => m.Value).ToJsonArray();
        
        input = Parameters is not null ? Render(Parameters, input) : input;

        return input;
    }

    public JsonNode? RenderOutput(JsonNode? input, JsonNode? result) {
        JsonNode? output;
        result = Return is not null ? Render(Return, result) : result;

        var pointerStr = ReturnPath.AsJsonPointer();
        var ptr = JsonPointer.Parse(pointerStr);

        if (ptr.Segments is { Length: > 0 }) {
            input?.InsertNodeAt(ptr, result);
            output = input;
        } else {
            output = result;
        }

        output = OutputPath.Evaluate(output).Matches?.ToJsonNode();

        return output;
    }

    private static JsonNode? Render(JsonNode template, JsonNode? input, Stack<string>? path = null) {
        path ??= new(new[] {""});

        var nodeKey = path.Peek();

        switch (template) {
            case JsonObject obj:
                var resultObj = new JsonObject();
                foreach ( var (key, value) in obj.AsEnumerable()) {
                    path.Push(nodeKey);
                    var renderedKey = RenderKey(key, input);
                    resultObj[key] = value is not null ? Render(value, input, path) : null;
                    path.Pop();
                }
                return resultObj;
            case JsonArray arr:
                var resultArr = new JsonArray();
                foreach (var item in arr) {
                    resultArr.Add(Render(item, input, path));
                }
                return resultArr;
            case JsonValue val:
                var valType = val.GetValue<object>();
                if (valType is string || (valType is JsonElement element && element.ValueKind is JsonValueKind.String))
                    return RenderMaybePath(nodeKey, valType.ToString()!, input);
                else return val?.Copy();
            default:
                throw new Exception("Uh oh");
        }
    }

    private static string RenderKey(string key, JsonNode? input) {
        return key;
    }

    public static JsonNode? RenderMaybePath(string key, string maybePath, JsonNode? input) {
        if (IsJsonPath(maybePath)) {
            var path = JsonPath.Parse(maybePath);
            var result = path.Evaluate(input);
            if (result.Matches is { Count: 0 })
                return null;
            if (result.Matches is { Count: 1 })
                return result.Matches[0].Value?.Copy();
            if (result.Matches is { Count: > 1 }) {
                var arr = new JsonArray();
                foreach ( var match in result.Matches) {
                    arr.Add(JsonSerializer.Deserialize<JsonNode>(match.Value));
                }
                return arr;
            }
            else return maybePath;
        }
        else return maybePath;
    }

    public static bool IsJsonPath(string str) => str.StartsWith("$");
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