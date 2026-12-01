using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;


namespace StepWise.Data.Converters;

public class JsonNodeConverter : ValueConverter<JsonNode?, string> {
    public JsonNodeConverter()
        : base(
            v => JsonSerializer.Serialize(v, JsonSerializerOptions.Default),
            v => JsonSerializer.Deserialize<JsonNode>(v, JsonSerializerOptions.Default)
        ) {}
}