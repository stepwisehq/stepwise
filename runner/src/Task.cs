
using System.Text.Json;

using StepWise.Orchestration;
using StepWise.Server.Orchestration;

namespace StepWise.Orchestration.Tasks;


public interface ITask {
    public static string Name { get; }
    public async Task Execute(ExecutionStep step, JsonElement properties) {}
}

public class HttpRequestTask : ITask {
    public static string Name { get; } = "HttpRequest";
}

public class HttpCheckTask : ITask {
    public static string Name { get; } = "HttpRequest";
}

public class TaskRegistry {
    public Dictionary<string, ITask> Tasks { get; } = new();

    public TaskRegistry(List<ITask> tasks) {
        tasks.ForEach(Task => Tasks.Add(typeof(Task).Name, Task));
    }
}