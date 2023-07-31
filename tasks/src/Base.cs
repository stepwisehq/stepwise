using System.Text.Json;
using Json.Schema;


namespace StepWise.Orchestration.Tasks;

public interface ITaskPlugin {
    public ITask Task { get; set; }
    public string PropSchema { get; set; }
}

public interface ITask {
    public Task<TaskResult> Execute(TaskContext ctx);
}

public record TaskContext {
    public required Guid TaskId { get; init; }
    public JsonElement Props { get; init; }
}

public record TaskResult {
    public bool Success { get; init; }
    public string? Error { get; init; }
    public JsonElement? Data { get; init; }
}

public interface IPluginHost {
    public void RegisterTask<T>(string name, JsonSchema propSchema) where T : ITask;
}

public interface IPlugin {
    public PluginDescriptor Descriptor { get; }

    public void Activate(IPluginHost host);
}

public record PluginDescriptor (string Name, string Type);