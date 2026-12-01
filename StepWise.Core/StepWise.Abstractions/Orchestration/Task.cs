using System.Text.Json.Nodes;

public interface ITaskResult {
    public bool Success { get; init; }
    public string? Error { get; init; }
    public string? Cause { get; init; }
    public JsonNode? Data { get; init; }
}

public record TaskResult : ITaskResult {
    public bool Success { get; init; }
    public string? Error { get; init; }
    public string? Cause { get; init; }
    public JsonNode? Data { get; init; }
}