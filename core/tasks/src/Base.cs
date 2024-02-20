using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;

using Json.Schema;
using System.Text.Json.Nodes;


namespace StepWise.Orchestration.Tasks;

public interface ITaskPlugin {
    public ITask Task { get; set; }
    public string PropSchema { get; set; }
}

public interface ITask {
    public Task<ITaskResult> Execute(TaskContext ctx);
}

public record TaskContext {
    public required Guid TaskId { get; init; }
    public JsonNode? Props { get; init; }
}

public record TaskResult : ITaskResult {
    public bool Success { get; init; }
    public string? Error { get; init; }
    public string? Cause { get; init; }
    public JsonNode? Data { get; init; }
}

public interface IPluginHost {
    public void RegisterTask<T>(string name, JsonSchema propSchema) where T : ITask;
}

public interface IPlugin {
    public PluginDescriptor Descriptor { get; }

    public void Activate(IPluginHost host);
}

public record PluginDescriptor (string Name, string Type);

public class TaskRegistry {
    private Dictionary<string, RegisteredTask> Tasks { get; } = new();

    public Task<List<RegisteredTask>> ListTasksAsync() {
        return Task.FromResult(Tasks.Values.ToList());
    }

    public void Register<T>(string name) where T : ITask {
        Tasks[name] = RegisteredTask.Create<T>(name, null);
    }

    public void Register<T>(string name, JsonSchema? propSchema) where T : ITask {
        Tasks[name] = RegisteredTask.Create<T>(name, propSchema);
    }

    public ITask Create(string name, IServiceProvider services) {
        if (Tasks.TryGetValue(name, out var registeredTask)) {
            Console.WriteLine($"Creating {registeredTask.Name}");
            return (ITask) ActivatorUtilities.CreateInstance(services, registeredTask.Task)!;
        } else {
            throw new Exception($"Task {name} not found.");
        }
    }
}

public record RegisteredTask {
    public string Name { get; private init; } = null!;
    public Type Task { get; private init; } = null!;
    public JsonSchema? PropSchema { get; private init; }

    public static RegisteredTask Create<T>(string name, JsonSchema? propSchema) where T: ITask {
        return new RegisteredTask {
            Name = name,
            Task = typeof(T),
            PropSchema = propSchema
        };
    }
}

public class PluginHost : IPluginHost {
    private TaskRegistry _tasks { get; }

    public PluginHost(TaskRegistry tasks) {
        _tasks = tasks;
    }

    public void RegisterTask<T>(string name, JsonSchema? propSchema) where T : ITask {
        Console.WriteLine($"Registering {typeof(T).Name}");
        _tasks.Register<T>(name, propSchema);
    }
}