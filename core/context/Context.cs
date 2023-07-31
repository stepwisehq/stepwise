using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

using Json.Path;

namespace StepWise.Context;




public static class ContextUtils {


    public static JsonNode? Render(JsonNode template, JsonObject input) {
        switch (template) {
            case JsonObject obj:
                var resultObj = new JsonObject();
                foreach ( var (key, value) in obj.AsEnumerable()) {
                    resultObj[key] = value is not null ? Render(value, input) : null;
                }
                return resultObj;
            case JsonArray arr:
                var resultArr = new JsonArray();
                foreach ( var item in arr) {
                    resultArr.Add(Render(item, input));
                }
                return resultArr;
            case JsonValue val:
                var valType = val.GetValue<object>();
                if (valType is string || (valType is JsonElement element && element.ValueKind is JsonValueKind.String))
                    return RenderMaybePath(valType.ToString()!, input);
                else return JsonSerializer.Deserialize<JsonValue>(val);
            default:
                throw new Exception("Uh oh");
        }
    }

    public static JsonNode? RenderMaybePath(string maybePath, JsonObject input) {
        if (IsJsonPath(maybePath)) {
            var path = JsonPath.Parse(maybePath);
            var result = path.Evaluate(input);
            if (result.Matches?.Count == 1)
                return JsonSerializer.Deserialize<JsonNode>(result.Matches[0].Value);
            if (result.Matches?.Count > 1) {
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