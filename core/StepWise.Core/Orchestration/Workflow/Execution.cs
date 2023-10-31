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

    public Execution(WorkflowRevision workflow) {
        OrgId = workflow.OrgId;
        Workflow = workflow;
    }

    public Execution(int orgId, WorkflowRevision workflow, List<BreakPoint>? breakpoints = null) {
        OrgId = orgId;
        Workflow = workflow;
        BreakPoints = breakpoints ?? new();

        var executionSteps = Workflow.Definition.Steps.Select(k => {
            var breakpoints = BreakPoints.FindAll(bp => bp.Step == k.Key);

            Step step = k.Value switch {
                PromptStepSpec prompt => new PromptStep(
                    orgId: OrgId,
                    id: Guid.NewGuid(),
                    key: k.Key,
                    breakpoints: breakpoints,
                    step: prompt
                ),
                TaskStepSpec task => new TaskStep(
                    orgId: OrgId,
                    id: Guid.NewGuid(),
                    key: k.Key,
                    breakpoints: breakpoints,
                    step: task
                ),
                PassStepSpec pass => new PassStep(
                    orgId: OrgId,
                    id: Guid.NewGuid(),
                    key: k.Key,
                    breakpoints: breakpoints,
                    step: pass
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

    public void RemoveBreakpoint(BreakPointRecord bp) {
        if (!ExecutionStepsByKey.TryGetValue(bp.State, out var exState)) throw new Exception($"State {bp.State} not found!");

        exState.RemoveBreakpoint(bp);
    }
}

public abstract class Step {
    public Guid
    Id { get; protected set; } = Guid.NewGuid();
    public StepType
    Type { get; private set; }
    public string
    Key { get; protected set; }
    public string?
    Name { get; protected set; }
    public int
    OrgId { get; protected set; }
    public StepStatus
    Status { get; protected set; } = StepStatus.Pending;
    public List<BreakPoint>
    BreakPoints { get; protected set; } = new();
    public List<Prompt>
    Prompts { get; protected set; } = new();
    public Execution?
    Execution { get; private set; }
    public Guid
    ExecutionId { get; private set; }
    private AbstractStepSpec?
    StepSpec { get; set; }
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
    protected Step(
        Guid id,
        string key,
        string name,
        int orgId,
        StepType type,
        string? nextStepKey,
        StepStatus status)
    {
        Id = id;
        Key = key;
        Name = name;
        OrgId = orgId;
        Type = type;
        NextStepKey = nextStepKey;
        Status = status;
    }

    public Step(Guid id, int orgId, string key, AbstractStepSpec state, List<BreakPoint> breakpoints)
        : this(orgId, key, state, breakpoints)
    {
        Id = id;
    }

    public Step(int orgId, string key, AbstractStepSpec step, List<BreakPoint> breakpoints) {
        OrgId = orgId;
        Key = key;
        Type = step.Type;
        StepSpec = step;
        NextStepKey = step.Next;
        BreakPoints = breakpoints;
    }

    public bool IsSatisfyingPrompts() =>
        Prompts.Count == 0 || Prompts.All(r => r.IsSatisfied);

    public abstract bool IsSatisfyingRequirements();
    protected abstract (ExecutionCommand, string?) _Tick(AbstractStepSpec state);

    public (ExecutionCommand, string?) Tick(AbstractStepSpec state) {
        if (BreakPoints.Exists(b => b.Step == Key && b.Status == Status))
            return (ExecutionCommand.Hold, null);

        if (Status == StepStatus.Pending) {
            Status = StepStatus.Running;
            StartedAt = DateTime.UtcNow;
        }

        return _Tick(state);
    }

    public void Respond(Guid responseId, object? value, bool replace = false) {
        var response = Prompts.Find(r => r.Id == responseId);
        if (response is null) throw new Exception("Response not found!");
        Respond(response.Key, value);
    }

    public void Respond(string key, Response resp, Guid authorId = new Guid()) {
        var oldResp = Prompts.Find(r => r.Key == key)
        ?? throw new Exception("Prompt not found!");

        if (oldResp.IsSatisfied) return;

        if (oldResp is AckPrompt ack && resp is AckResponse ackResp)
            ack.Respond(authorId);
        else
            throw new Exception("Uknown prompt/resp pair!");
    }

    public void Respond(string key, object? value, bool replace = false) {
        var oldResp = Prompts.Find(r => r.Key == key)
        ?? throw new Exception("Prompt not found!");

        if (oldResp.IsSatisfied && !replace) return;
        // oldResp.SetValue(value);
    }

    public void RemoveBreakpoint(BreakPointRecord bp) {
        BreakPoints.RemoveAll(b => b.Step == bp.State && b.Status == bp.Status);
    }

    public void End(StepStatus status) {
        Status = status;
        FinishedAt = DateTime.UtcNow;
        Duration = FinishedAt - StartedAt;
    }
}

public class PassStep : Step {
    // Entity Framework constructor
    private PassStep(
        Guid id,
        string key,
        string name,
        int orgId,
        StepType type,
        string? nextStepKey,
        StepStatus status
    ) : base(id, key, name, orgId, type, nextStepKey, status) {}

    public PassStep(Guid id, int orgId, string key, List<BreakPoint> breakpoints, PassStepSpec step)
    : base(id, orgId, key, step, breakpoints) {}

    public override bool IsSatisfyingRequirements() => true;

    protected override (ExecutionCommand, string?) _Tick(AbstractStepSpec state) {
        if (IsSatisfyingRequirements()) {
            End(StepStatus.Succeeded);
            var command = state.IsTerminal ? ExecutionCommand.Succeed : ExecutionCommand.Continue;
            return (command, NextStepKey);
        }
        else return (ExecutionCommand.Hold, null);
    }
}

public class PromptStep : Step {
    // Entity Framework constructor
    private PromptStep(
        Guid id,
        string key,
        string name,
        int orgId,
        StepType type,
        string? nextStepKey,
        StepStatus status
    ) : base(id, key, name, orgId, type, nextStepKey, status) {}

    public PromptStep(Guid id, int orgId, string key, List<BreakPoint> breakpoints, PromptStepSpec step, Dictionary<string, Guid>? userMap = null)
        : base(id, orgId, key, step, breakpoints)
    {
        userMap ??= new();
        var prompts = step.Prompts.Select(k => {
            var key = k.Key;
            var statePrompt = k.Value;
            Prompt prompt = statePrompt switch {
                // BooleanPromptSpec => new PromptBool() { Key = key, Name = statePrompt.Name, ExecutionStep = this},
                // TextPromptSpec => new PromptText() { Key = key, Name = statePrompt.Name, ExecutionStep = this},
                ApprovalPromptSpec spec => spec.Create(key, new()),
                AckPromptSpec => new AckPrompt() { Key = key, Name = statePrompt.Name, ExecutionStep = this},
                _ => throw new ArgumentException("Unsupported")
            };
            return prompt;
        }).ToList();

        Prompts = prompts;
    }


    public override bool IsSatisfyingRequirements() =>
        IsSatisfyingPrompts();

    protected override (ExecutionCommand, string?) _Tick(AbstractStepSpec state) {
        if (IsSatisfyingRequirements()) {
            End(StepStatus.Succeeded);
            var command = state.IsTerminal ? ExecutionCommand.Succeed : ExecutionCommand.Continue;
            return (command, NextStepKey);
        }
        else return (ExecutionCommand.Hold, null);
    }
}

public class TaskStep : Step {
    public bool IsComplete { get; private set; }
    // Entity Framework constructor
    private TaskStep(
        Guid id,
        string key,
        string name,
        int orgId,
        StepType type,
        string? nextStepKey,
        StepStatus status
    ) : base(id, key, name, orgId, type, nextStepKey, status) {}

    public TaskStep(Guid id, int orgId, string key, List<BreakPoint> breakpoints, TaskStepSpec step)
        : base(id, orgId, key, step, breakpoints) {}

    public override bool IsSatisfyingRequirements() =>
        IsSatisfyingPrompts() && IsComplete;

    protected override (ExecutionCommand, string?) _Tick(AbstractStepSpec state) {
        if (IsSatisfyingRequirements()) {
            End(StepStatus.Succeeded);
            var command = state.IsTerminal ? ExecutionCommand.Succeed : ExecutionCommand.Continue;
            return (command, NextStepKey);
        }
        else return (ExecutionCommand.Hold, null);
    }

    public void Complete() {
        IsComplete = true;
    }
}
