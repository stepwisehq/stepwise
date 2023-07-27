
using System.Text.Json;

using StepWise.Orchestration;
using StepWise.Orchestration.Tasks;
using StepWise.Server.Orchestration;


namespace StepWise.Runner.Tasks;

public class TaskRegistry {
    public Dictionary<string, Type> Tasks { get; } = new();

    public void Register<T>(string name) where T : ITask {
        Tasks[name] = typeof(T);
    }

    public ITask Create(string name, IServiceProvider services) {
        if (Tasks.TryGetValue(name, out var type)) {
            Console.WriteLine($"Creating {type.Name}");
            return (ITask) ActivatorUtilities.CreateInstance(services, type)!;
        } else {
            throw new Exception($"Task {name} not found.");
        }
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