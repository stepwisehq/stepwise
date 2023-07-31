
using System.Text.Json;
using Json.Schema;
using StepWise.Orchestration;
using StepWise.Orchestration.Tasks;
using StepWise.Server.Orchestration;


namespace StepWise.Runner.Tasks;

public class TaskRegistry {
    public Dictionary<string, RegisteredTask> Tasks { get; } = new();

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

public class TaskRun {
    private ITask _task { get; }

    public TaskRun(ITask task) {
        _task = task;
    }

    public async Task Execute(TaskContext ctx) {
        await _task.Execute(ctx);
    }
}