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
    public ExecutionStepStatus Status { get; init; } = ExecutionStepStatus.Pending;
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
    public ExecutionStep?
    CurrentStep { get; private set; }
    public Guid
    CurrentStepId { get; private set; }
    public List<ExecutionStep>
    ExecutionSteps { get; init; } = new();
    public Dictionary<string, ExecutionStep>
    ExecutionStepsByKey { get; } = new();
    public List<BreakPoint>
    BreakPoints { get; init; } = new();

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

    public Execution(int orgId, WorkflowRevision workflow) :
        this(orgId, workflow, new List<BreakPoint>()) {}

    public Execution(int orgId, WorkflowRevision workflow, List<BreakPoint> breakpoints) {
        OrgId = orgId;
        Workflow = workflow;
        BreakPoints = breakpoints;

        var executionSteps = Workflow.Definition.Steps.Select(k => {
            var breakpoints = BreakPoints.FindAll(bp => bp.Step == k.Key);

            ExecutionStep step = k.Value switch {
                PromptStep prompt => new ExecutionPromptStep(
                    orgId: OrgId,
                    id: Guid.NewGuid(),
                    key: k.Key,
                    breakpoints: breakpoints,
                    step: prompt
                ),
                TaskStep task => new ExecutionTaskStep(
                    orgId: OrgId,
                    id: Guid.NewGuid(),
                    key: k.Key,
                    breakpoints: breakpoints,
                    step: task
                ),
                _ => throw new ArgumentException("Unsupported")
            };

            return step;
        }).ToList();
        ExecutionSteps = executionSteps;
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
        if (!Workflow.Definition.Steps.TryGetValue(CurrentStep!.Key, out var state))
            throw new Exception($"State {CurrentStep} not found in state definition!");

        if (!ExecutionStepsByKey.TryGetValue(CurrentStep!.Key, out var ex)) {
            throw new Exception($"ExecutionState missing for {CurrentStep}!");
        }

        var result = ex.Tick(state);

        return result switch {
            (ExecutionCommand.Continue, not null) => Continue(result.Item2),
            (ExecutionCommand.Hold, _) => Hold(),
            (ExecutionCommand.Succeed, _) => Succeed(),
            (ExecutionCommand.Error, _) => Error(),
            (ExecutionCommand.Fail, _) => Fail(),
            _ => throw new Exception($"Unsupported state {result}")
        };
    }

    public void Respond(Guid stateId, short responseId, object value) {
        var exState = ExecutionSteps.Find(e => e.Id == stateId)
        ?? throw new Exception($"State with Id {stateId} not found!");
        exState.Respond(responseId, value);
    }

    public Execution Respond(string state, string key, object? value) {
        if (!ExecutionStepsByKey.TryGetValue(state, out var exState)) throw new Exception($"State {state} not found!");
        exState.Respond(key, value);
        return this;
    }

    public Execution CompleteTask(string state) {
        if (!ExecutionStepsByKey.TryGetValue(state, out var exState)) throw new Exception($"State {state} not found!");

        if (exState is ExecutionTaskStep task) {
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

    public void RemoveBreakpoint(BreakPointRecord bp) {
        if (!ExecutionStepsByKey.TryGetValue(bp.State, out var exState)) throw new Exception($"State {bp.State} not found!");

        exState.RemoveBreakpoint(bp);
    }
}

public abstract class ExecutionPrompt {
    public ushort
    Id { get; init; }
    public abstract PromptType
    Type { get; }
    public required string
    Key { get; init; }
    public string?
    Name { get; init; }
    public short
    ExecutionStepId { get; init; }
    public required ExecutionStep
    ExecutionStep { get; init; }
    public bool
    IsSatisfied { get; protected set; }

    public abstract void SetValue(object? value);
    public abstract object? GetValue();
}

public abstract class ExecutionPrompt<TValue>: ExecutionPrompt {
    public abstract TValue? Value { get; set; }
}

public class ExecutionPromptBool : ExecutionPrompt<bool?> {
    public override PromptType
    Type => PromptType.Boolean;
    public override bool? Value { get; set; }

    public override void SetValue(object? value) {
        if (value is not bool b) throw new ArgumentException("Value must be bool");
        Value = b;
        IsSatisfied = true;
    }

    public override object? GetValue() => Value;
}

public class ExecutionPromptText : ExecutionPrompt<string?> {
    public override PromptType
    Type => PromptType.Text;
    public override string? Value { get; set; }

    public override void SetValue(object? value) {
        if (value is not string s) throw new ArgumentException("Value must be bool");
        Value = s;
        IsSatisfied = true;
    }

    public override object? GetValue() => Value;
}

public class ExecutionPromptNumber : ExecutionPrompt<double?> {
    public override PromptType
    Type => PromptType.Number;
    public override double? Value { get; set; }

    public override void SetValue(object? value) {
        if (value is not double s) throw new ArgumentException("Value must be double");
        Value = s;
        IsSatisfied = true;
    }

    public override object? GetValue() => Value;
}

public class ExecutionPromptApproval : ExecutionPrompt<bool?> {
    public override PromptType
    Type => PromptType.Boolean;
    public override bool? Value { get; set; }

    public override void SetValue(object? value) {
        if (value is not bool b) throw new ArgumentException("Value must be bool");
        Value = b;
        IsSatisfied = true;
    }

    public override object? GetValue() => Value;
}

public class ExecutionPromptAck : ExecutionPromptBool {}


public abstract class ExecutionStep {
    public StepType
    Type { get; private set; }
    public Guid
    Id { get; protected set; } = Guid.NewGuid();
    public string
    Key { get; protected set; }
    public string?
    Name { get; protected set; }
    public int
    OrgId { get; protected set; }
    public ExecutionStepStatus
    Status { get; protected set; } = ExecutionStepStatus.Pending;
    public List<BreakPoint>
    BreakPoints { get; protected set; } = new();
    public List<ExecutionPrompt>
    Prompts { get; protected set; } = new();
    public Execution?
    Execution { get; private set; }
    public Guid
    ExecutionId { get; private set; }
    private AbstractStep?
    Step { get; set; }
    public string?
    NextStepKey { get; private set; }
    public bool
    IsTerminal { get; private set; }
    public DateTime?
    StartedAt { get; set; }
    public DateTime?
    FinishedAt { get; set; }
    public TimeSpan?
    Duration { get; set; }

    // Entity Framework constructor
    protected ExecutionStep(
        Guid id,
        string key,
        string name,
        int orgId,
        StepType type,
        string? nextStepKey,
        ExecutionStepStatus status)
    {
        Id = id;
        Key = key;
        Name = name;
        OrgId = orgId;
        Type = type;
        NextStepKey = nextStepKey;
        Status = status;
    }

    public ExecutionStep(Guid id, int orgId, string key, AbstractStep state, List<BreakPoint> breakpoints)
        : this(orgId, key, state, breakpoints)
    {
        Id = id;
    }

    public ExecutionStep(int orgId, string key, AbstractStep step, List<BreakPoint> breakpoints) {
        OrgId = orgId;
        Key = key;
        Type = step.Type;
        Step = step;
        NextStepKey = step.Next;
        BreakPoints = breakpoints;
    }

    public bool IsSatisfyingPrompts() =>
        Prompts.Count == 0 || Prompts.All(r => r.IsSatisfied);

    public abstract bool IsSatisfyingRequirements();
    protected abstract (ExecutionCommand, string?) _Tick(AbstractStep state);

    public (ExecutionCommand, string?) Tick(AbstractStep state) {
        if (BreakPoints.Exists(b => b.Step == Key && b.Status == Status))
            return (ExecutionCommand.Hold, null);

        if (Status == ExecutionStepStatus.Pending) {
            Status = ExecutionStepStatus.Running;
            StartedAt = DateTime.UtcNow;
        }

        return _Tick(state);
    }

    public void Respond(short responseId, object? value, bool replace = false) {
        var response = Prompts.Find(r => r.Id == responseId);
        if (response is null) throw new Exception("Response not found!");
        Respond(response.Key, value);
    }

    public void Respond(string key, object? value, bool replace = false) {
        var oldResp = Prompts.Find(r => r.Key == key)
        ?? throw new Exception("Response not found!");

        if (oldResp.IsSatisfied && !replace) return;
        oldResp.SetValue(value);
    }

    public void RemoveBreakpoint(BreakPointRecord bp) {
        BreakPoints.RemoveAll(b => b.Step == bp.State && b.Status == bp.Status);
    }

    public void End(ExecutionStepStatus status) {
        Status = status;
        FinishedAt = DateTime.UtcNow;
        Duration = FinishedAt - StartedAt;
    }
}

public class ExecutionPromptStep : ExecutionStep {
    // Entity Framework constructor
    private ExecutionPromptStep(
        Guid id,
        string key,
        string name,
        int orgId,
        StepType type,
        string? nextStepKey,
        ExecutionStepStatus status
    ) : base(id, key, name, orgId, type, nextStepKey, status) {}

    public ExecutionPromptStep(Guid id, int orgId, string key, List<BreakPoint> breakpoints, PromptStep step)
        : base(id, orgId, key, step, breakpoints)
    {
        var responses = step.Prompts.Select(k => {
            var key = k.Key;
            var statePrompt = k.Value;
            ExecutionPrompt prompt = statePrompt switch {
                BooleanPrompt => new ExecutionPromptBool() { Key = key, Name = statePrompt.Name, ExecutionStep = this},
                TextPrompt => new ExecutionPromptText() { Key = key, Name = statePrompt.Name, ExecutionStep = this},
                ApprovalPrompt => new ExecutionPromptApproval() { Key = key, Name = statePrompt.Name, ExecutionStep = this},
                AckPrompt => new ExecutionPromptAck() { Key = key, Name = statePrompt.Name, ExecutionStep = this},
                _ => throw new ArgumentException("Unsupported")
            };
            return prompt;
        }).ToList();

        Prompts = responses;
    }


    public override bool IsSatisfyingRequirements() =>
        IsSatisfyingPrompts();

    protected override (ExecutionCommand, string?) _Tick(AbstractStep state) {
        if (IsSatisfyingRequirements()) {
            End(ExecutionStepStatus.Succeeded);
            var command = state.IsTerminal ? ExecutionCommand.Succeed : ExecutionCommand.Continue;
            return (command, NextStepKey);
        }
        else return (ExecutionCommand.Hold, null);
    }
}

public class ExecutionTaskStep : ExecutionStep {
    public bool IsComplete { get; private set; }
    // Entity Framework constructor
    private ExecutionTaskStep(
        Guid id,
        string key,
        string name,
        int orgId,
        StepType type,
        string? nextStepKey,
        ExecutionStepStatus status
    ) : base(id, key, name, orgId, type, nextStepKey, status) {}

    public ExecutionTaskStep(Guid id, int orgId, string key, List<BreakPoint> breakpoints, TaskStep step)
        : base(id, orgId, key, step, breakpoints) {}

    public override bool IsSatisfyingRequirements() =>
        IsSatisfyingPrompts() && IsComplete;

    protected override (ExecutionCommand, string?) _Tick(AbstractStep state) {
        if (IsSatisfyingRequirements()) {
            End(ExecutionStepStatus.Succeeded);
            var command = state.IsTerminal ? ExecutionCommand.Succeed : ExecutionCommand.Continue;
            return (command, NextStepKey);
        }
        else return (ExecutionCommand.Hold, null);
    }

    public void Complete() {
        IsComplete = true;
    }
}
