using System.Text.Json;
using System.Text.Json.Nodes;
using Fluid;
using Json.Path;
using Json.Pointer;
using Microsoft.AspNetCore.Components.RenderTree;


namespace StepWise.Orchestration;

public class RunData {
    public int OrgId { get; init; }
    public Guid Id { get; init; }
    public Run? Run { get; init; }
    public Guid RunId { get; init; }
    public Guid? InputStepId { get; init; }
    public Guid? OutputStepId { get; init; }

    public JsonElement Data { get; init; }
}

public record RunContextSet {
    public RunContext?
    Run { get; init; }
    public StepContext?
    Step { get; init; }
    public JsonNode?
    Input { get; init; }
    public JsonNode?
    Output { get; init; }
    public Dictionary<string, string>
    Secrets { get; init; } = [];
}

public record RunContext {
    public required Guid
    RunId { get; init; }
    public required Guid
    AuthorId { get; init; }
    public required DateTime
    StartedAt { get; init; }
}

public record StepContext {}


public class StepRenderer {
    public JsonPath InputPath { get; init; } = JsonPath.Parse("$");
    public JsonObject? Parameters { get; init; }
    public JsonObject? Return { get; init; }
    public JsonPath ReturnPath { get; init; } = JsonPath.Parse("$");
    public JsonPath OutputPath { get; init; } = JsonPath.Parse("$");


    public JsonNode? RenderInput(JsonNode? input, RunContextSet ctx) {
        var inputMatches = InputPath.Evaluate(input).Matches;

        if (inputMatches is {Count: 0})
            input = null;
        else if (inputMatches is {Count: 1})
            input = inputMatches[0].Value;
        else
            input = inputMatches?.Select(m => m.Value).ToJsonArray();

        ctx = ctx with { Input = input };

        var renderer = new ContextRenderer {
            PathNode = ctx.Input,
            ContextNode = JsonSerializer.SerializeToNode(ctx),
        };
        input = Parameters is not null ? renderer.Render(Parameters) : input;

        return input;
    }

    public JsonNode? RenderOutput(JsonNode? input, JsonNode? result, RunContextSet ctx) {
        JsonNode? output;
        if (Return is not null) {
            var ctxNode = JsonSerializer.SerializeToNode(ctx);
            var renderer = new ContextRenderer { ContextNode = ctxNode, PathNode = result };
            result = renderer.Render(Return);
        }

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
}

public class ContextRenderer {
    public JsonNode? PathNode { get; init; }
    public JsonNode? ContextNode { get; init; }

    public static JsonNode? Render(JsonNode? template, JsonNode? contextNode, JsonNode? pathNode) {
        var renderer = new ContextRenderer { ContextNode = contextNode, PathNode = pathNode};
        return renderer.Render(template);
    }

    public JsonNode? Render(JsonNode? template, Stack<string>? path = null) {
        path ??= new([""]);

        var nodeKey = path.Peek();

        switch (template) {
            case JsonObject obj:
                var resultObj = new JsonObject();
                foreach ( var (key, value) in obj.AsEnumerable()) {
                    path.Push(nodeKey);
                    var renderedKey = RenderKey(key);
                    resultObj[key] = value is not null ? Render(value, path) : null;
                    path.Pop();
                }
                return resultObj;
            case JsonArray arr:
                var resultArr = new JsonArray();
                foreach (var item in arr) {
                    resultArr.Add(Render(item, path));
                }
                return resultArr;
            case JsonValue val:
                var valType = val.GetValue<object>();
                if (valType is string || (valType is JsonElement element && element.ValueKind is JsonValueKind.String))
                    return RenderField(nodeKey, valType.ToString()!);
                else return val?.DeepClone();
            default:
                throw new Exception("Uh oh");
        }
    }

    private static string RenderKey(string key) {
        return key;
    }

    public JsonNode? RenderField(string key, string field) {
        if (IsJsonPath(field)) return RenderJsonPath(key, field, PathNode!);
        return RenderTemplate(key, field);
    }

    public JsonNode? RenderJsonPath(string key, string pathStr, JsonNode? input) {
        var path = JsonPath.Parse(pathStr);
        var result = path.Evaluate(input);
        if (result.Matches is { Count: 0 })
            return null;
        if (result.Matches is { Count: 1 })
            return result.Matches[0].Value?.DeepClone();
        if (result.Matches is { Count: > 1 }) {
            var arr = new JsonArray();
            foreach ( var match in result.Matches) {
                arr.Add(JsonSerializer.Deserialize<JsonNode>(match.Value));
            }
            return arr;
        }
        else return pathStr;
    }

    public JsonNode? RenderTemplate(string key, string maybePath) {
        var options = new TemplateOptions { MaxSteps = 10 };
        options.MemberAccessStrategy.Register<RunContextSet>();

        var parser = new FluidParser(new FluidParserOptions {AllowFunctions = true});
        var template = parser.Parse(maybePath);
        var model = ContextNode ?? new JsonObject();
        var templateContext = new TemplateContext(model, options);
        return template.Render(templateContext);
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