using System.Text.Json;
using System.Text.Json.Serialization;
using DotNext.Text.Json;


namespace StepWise.Prose.Text.Json;


public static class ProseJson {
    public static JsonSerializerOptions JsonOptions { get; } = new JsonSerializerOptions() {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = {
            new OptionalConverterFactory(),
        },
    };
}