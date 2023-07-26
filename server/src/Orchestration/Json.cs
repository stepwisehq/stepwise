using System.Text.Json;
using System.Text.Json.Serialization;


namespace StepWise.Server.Orchestration;

public static class JsonSettings {
    public static JsonSerializerOptions JsonOptions = new JsonSerializerOptions {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = {
            new JsonStringEnumConverter()
        }
    };
}