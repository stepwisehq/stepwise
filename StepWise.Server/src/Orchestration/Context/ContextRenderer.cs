using System.Text.Json;
using System.Text.Json.Nodes;
using Fluid;
using Json.Path;

namespace StepWise.Orchestration;

public class ContextRenderer {
    public JsonNode? PathNode { get; init; }
    public JsonNode? ContextNode { get; init; }

    public static JsonNode? Render(JsonNode? template, TemplateContextSet ctx) =>
        Render(template, ctx.ToJsonNode(), ctx.Input);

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
        options.MemberAccessStrategy.Register<TemplateContextSet>();

        var parser = new FluidParser(new FluidParserOptions {AllowFunctions = true});
        var template = parser.Parse(maybePath);
        var model = ContextNode ?? new JsonObject();
        var templateContext = new TemplateContext(model, options);
        return template.Render(templateContext);
    }

    public static bool IsJsonPath(string str) => str.StartsWith("$");
}