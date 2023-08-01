
using System.Text.Json;
using Json.Schema;
using StepWise.Orchestration;
using StepWise.Orchestration.Tasks;

namespace StepWise.Runner.Tasks;


public class TaskRun {
    private ITask _task { get; }

    public TaskRun(ITask task) {
        _task = task;
    }

    public async Task Execute(TaskContext ctx) {
        await _task.Execute(ctx);
    }
}