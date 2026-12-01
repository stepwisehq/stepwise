using System.Text.Json;
using System.Text.Json.Nodes;
using Fluid;
using Fluid.Ast;
using Fluid.Parser;

namespace StepWise.Orchestration;


public record TemplateInfo {
    public HashSet<string> Secrets = [];
    public HashSet<string> Variables = [];
}

public class TemplateParser {
    private TemplateInfo _info = new();

    public static TemplateInfo Parse(JsonNode? template) {
        return new TemplateParser()._Parse(template);
    }

    private TemplateInfo _Parse(JsonNode? template) {
        _info = new();
        _DoParse(template);
        return _info;
    }

    private void _DoParse(JsonNode? template, Stack<string>? path = null) {
        path ??= new([""]);

        var nodeKey = path.Peek();

        switch (template) {
            case JsonObject obj:
                foreach ( var (key, value) in obj.AsEnumerable()) {
                    path.Push(nodeKey);
                    _DoParse(value, path);
                    path.Pop();
                }
                return;
            case JsonArray arr:
                foreach (var item in arr) {
                    _DoParse(item, path);
                }
                return;
            case JsonValue val:
                var valType = val.GetValue<object>();
                if (valType is string || (valType is JsonElement element && element.ValueKind is JsonValueKind.String))
                    ParseField(nodeKey, valType.ToString()!);
                return;
            case null:
                return;
            default:
                throw new Exception("Uh oh");
        }
    }

    public void ParseField(string key, string field) {
        if (IsJsonPath(field)) return;
        ParseFluidField(field);
    }

    public void ParseFluidField(string field) {
        var options = new TemplateOptions { MaxSteps = 10 };
        options.MemberAccessStrategy.Register<TemplateContextSet>();
        options.MemberAccessStrategy.MemberNameStrategy = MemberNameStrategies.CamelCase;

        var parser = new FluidParser(new FluidParserOptions {AllowFunctions = true});
        var template = parser.Parse(field) as FluidTemplate;
        foreach (var stmt in template?.Statements ?? []) {
            if (stmt is not OutputStatement output) return;
            if (output.Expression is not MemberExpression exp) return;
            if (exp.Segments[0] is not IdentifierSegment ident1) return;
            if (exp.Segments.Count < 2 || exp.Segments[1] is not IdentifierSegment ident2) return;

            if (ident1.Identifier == "secrets") _info.Secrets.Add(ident2.Identifier);
            if (ident1.Identifier == "vars") _info.Variables.Add(ident2.Identifier);
        }
    }

    public static bool IsJsonPath(string str) => str.StartsWith("$");
}