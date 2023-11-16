using System.Text.Json.Nodes;


namespace StepWise.Orchestration;

public class TaskStep : Step {
    public string Task { get; init; }
    public JsonNode? Parameters { get; private set; }
    public JsonNode? TaskOutput { get; private set; }
    public bool IsComplete { get; private set; }
    // Entity Framework constructor
    private TaskStep(string key, string task) : base(key) { Task = task; }

    public TaskStep(Guid id, int orgId, string key, string task, TaskStepSpec spec)
        : base(id, orgId, key, spec) { Task = task; }

    public override bool IsSatisfyingRequirements() =>
        IsSatisfyingPrompts() && IsComplete;

    public void Succeed(ITaskResult result) {
        TaskOutput = result.Data;
        IsComplete = true;
    }

    public Command Tick(JsonNode? input) {
        _Tick();
        if (IsSatisfyingRequirements()) {
            End(StepStatus.Succeeded);
            var result = Spec.RenderOutput(input, TaskOutput);
            Command command = Spec.IsTerminal ? Command.Succeed(TaskOutput) : Command.Continue(NextStepKey, result);
            return command;
        }
        else {
            Parameters = Spec.RenderInput(input);
            return Command.Hold();
        }
    }

    public void Complete() {
        IsComplete = true;
    }
}