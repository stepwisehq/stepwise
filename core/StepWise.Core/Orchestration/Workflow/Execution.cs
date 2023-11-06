using StepWise.Data.Models.Interceptors;

namespace StepWise.Orchestration;


public enum ExecutionCommand {
    Hold = 0,
    Continue = 1,
    Error = 2,
    Succeed = 3,
    Fail = 4,
}

public class BreakPoint {
    public required string Step { get; init; }
    public StepStatus Status { get; init; } = StepStatus.Pending;
}

public class Execution : IHasInit {
    public Guid
    Id { get; init; } = Guid.NewGuid();
    public int
    OrgId { get; private set; }
    public ExecutionStatus
    Status { get; private set; } = ExecutionStatus.Running;
    public WorkflowRevision
    Workflow { get; init; } = null!;
    public Step?
    CurrentStep { get; private set; }
    public Guid
    CurrentStepId { get; private set; }
    public List<Step>
    ExecutionSteps { get; init; } = new();
    public Dictionary<string, Step>
    ExecutionStepsByKey { get; } = new();

    public DateTime
    CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime?
    UpdatedAt { get; set; }

    public DateTime?
    StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime?
    FinishedAt { get; set; }
    public TimeSpan?
    Duration { get; set; }

    // Entity Framework constructor
    private Execution(
        Guid id,
        int orgId,
        ExecutionStatus status,
        Guid currentStepId)
    {
        Id = id;
        OrgId = orgId;
        Status = status;
        CurrentStepId = currentStepId;
    }

    public Execution(WorkflowRevision workflow) {
        OrgId = workflow.OrgId;
        Workflow = workflow;
    }

    public Execution(WorkflowRevision workflow, List<Step> steps) {
        OrgId = workflow.OrgId;
        Workflow = workflow;
        ExecutionSteps = steps;
        Init();
    }

    public void Init() {
        Console.WriteLine("We are initing");
        Console.Write(ExecutionSteps.Count);
        ExecutionSteps.ForEach(s => ExecutionStepsByKey[s.Key] = s);
        CurrentStep = ExecutionSteps.Find(s => s.Key == Workflow.Definition.StartAt);
    }

    public void Run() {
        while (Tick()) {}
    }

    public bool Tick() {
        if (!Workflow.Definition.Steps.TryGetValue(CurrentStep!.Key, out var spec))
            throw new Exception($"State {CurrentStep} not found in state definition!");

        if (!ExecutionStepsByKey.TryGetValue(CurrentStep!.Key, out var step)) {
            throw new Exception($"ExecutionState missing for {CurrentStep}!");
        }

        var result = (step, spec) switch {
            (PassStep passStep, PassStepSpec passSpec) => passStep.Tick(passSpec),
            (PromptStep promptStep, PromptStepSpec promptSpec) => promptStep.Tick(promptSpec),
            (TaskStep taskStep, TaskStepSpec taskSpec) => taskStep.Tick(taskSpec),
            _ => throw new Exception($"Could not tick {step.Type} step with {spec.Type} spec.")
        };

        return result switch {
            (ExecutionCommand.Continue, not null) => Continue(result.Item2),
            (ExecutionCommand.Hold, _) => Hold(),
            (ExecutionCommand.Succeed, _) => Succeed(),
            (ExecutionCommand.Error, _) => Error(),
            (ExecutionCommand.Fail, _) => Fail(),
            _ => throw new Exception($"Unsupported state {result}")
        };
    }

    public void Respond(Guid stateId, Guid responseId, object value) {
        var exState = ExecutionSteps.Find(e => e.Id == stateId)
        ?? throw new Exception($"State with Id {stateId} not found!");
        exState.Respond(responseId, value);
    }

    public Execution Respond(string state, string key, Response resp, Guid authorId = new Guid()) {
        if (!ExecutionStepsByKey.TryGetValue(state, out var exState)) throw new Exception($"State {state} not found!");
        exState.Respond(key, resp, authorId);
        return this;
    }

    public Execution Respond(string state, string key, object? value) {
        if (!ExecutionStepsByKey.TryGetValue(state, out var exState)) throw new Exception($"State {state} not found!");
        exState.Respond(key, value);
        return this;
    }

    public Execution CompleteTask(string state) {
        if (!ExecutionStepsByKey.TryGetValue(state, out var exState)) throw new Exception($"State {state} not found!");

        if (exState is TaskStep task) {
            task.Complete();
        }
        else throw new Exception($"State {state} is not a task!");
        return this;
    }

    private bool Continue(string next) {
        CurrentStep = ExecutionSteps.Find(s => s.Key == next);
        return true;
    }

    private static bool Hold() => false;

    private bool Succeed() {
        Status = ExecutionStatus.Succeeded;
        FinishedAt = DateTime.UtcNow;
        Duration = FinishedAt - StartedAt;
        return false;
    }

    private bool Error() {
        Status = ExecutionStatus.Failed;
        Duration = FinishedAt - StartedAt;
        return false;
    }

    private bool Fail() {
        Status = ExecutionStatus.Failed;
        Duration = FinishedAt - StartedAt;
        return false;
    }
}
