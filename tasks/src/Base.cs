using System.Text.Json;
using OneOf;
using StepWise.Orchestration.Tasks;

namespace StepWise.Orchestration.Tasks;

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
    public void RegisterTask<T>(string name) where T : ITask;
}

public interface IPlugin {
    public PluginDescriptor Descriptor { get; }

    public void Activate(IPluginHost host);
}

public record PluginDescriptor (string Name, string Type);