using System.Text.Json.Nodes;


namespace StepWise.Orchestration;

public class TaskStep : Step {
    public string Task { get; init; }
    public Guid? Token { get; set; }
    public JsonNode? TaskOutput { get; private set; }
    public bool IsComplete { get; private set; }
    // Entity Framework constructor
    private TaskStep(string key, string task) : base(key) { Task = task; }

    public TaskStep(Guid id, int orgId, string key, string task, TaskStepSpec spec)
        : base(id, orgId, key, spec) { Task = task; }

    public override bool IsSatisfyingRequirements() =>
        IsSatisfyingPrompts() && IsComplete;

    public void HandleResult(ITaskResult result) {
        TaskOutput = result.Data;
        IsComplete = true;

        if (!result.Success) {
            Error = result.Error ?? "StepWise.TaskFailed";
            ErrorCause = result.Cause ?? "Uknown task failure cause";
        }
    }

    public Command Tick(JsonNode? input) {
        _Tick();
        if (IsSatisfyingRequirements()) {
            var result = Spec.RenderOutput(input, TaskOutput);

            if (Error is not null) {
                End(StepStatus.Failed);
                return Command.Fail();
            }

            End(StepStatus.Succeeded);
            Command command = Spec.IsTerminal ? Command.Succeed(TaskOutput) : Command.Continue(NextStepKey, result);
            return command;
        }
        else {
            return Command.Hold();
        }
    }

    public void Complete() {
        IsComplete = true;
    }
}