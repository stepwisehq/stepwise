using System.Text.Json.Nodes;
using Json.Path;
using Json.Pointer;


namespace StepWise.Orchestration;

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
            ContextNode = ctx.ToJsonNode(),
        };
        input = Parameters is not null ? renderer.Render(Parameters) : input;

        return input;
    }

    public JsonNode? RenderOutput(JsonNode? input, JsonNode? result, RunContextSet ctx) {
        JsonNode? output;
        if (Return is not null) {
            var ctxNode = ctx.ToJsonNode();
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