using StepWise.Data.Models.Interceptors;

namespace StepWise.Server.Orchestration;


public enum ExecutionCommand {
    Hold = 0,
    Continue = 1,
    Error = 2,
    Succeed = 3,
    Fail = 4,
}

public enum ExecutionStatus {
    Running = 0,
    Succeeded = 1,
    Failed = 2,
    TimedOut = 3,
    Aborted = 4,
}

public readonly record struct BreakPointRecord(string State, ExecutionStepStatus Status);

public class BreakPoint {
    public required string State { get; init; }
    public ExecutionStepStatus Status { get; init; } = ExecutionStepStatus.Pending;
}

public class Execution : IHasInit {
    public Guid
    Id { get; init; } = Guid.NewGuid();
    public int
    OrgId { get; private set; }
    public ExecutionStatus
    Status { get; private set; } = ExecutionStatus.Running;
    public Workflow
    Workflow { get; init; } = null!;
    public ExecutionStep?
    CurrentStep { get; private set; }
    public Guid
    CurrentStepId { get; private set; }
    public List<ExecutionStep>
    ExecutionSteps { get; init; } = new();
    public Dictionary<string, ExecutionStep>
    ExecutionStepsByName { get; } = new();
    public List<BreakPoint>
    BreakPoints { get; init; } = new();

    public DateTime?
    StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime?
    FinishedAt { get; set; }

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

    public Execution(int orgId, Workflow workflow) :
        this(orgId, workflow, new List<BreakPoint>()) {}

    public Execution(int orgId, Workflow workflow, List<BreakPoint> breakpoints) {
        OrgId = orgId;
        Workflow = workflow;
        BreakPoints = breakpoints;

        var executionSteps = Workflow.Definition.States.Select(k => {
            var breakpoints = BreakPoints.FindAll(bp => bp.State == k.Key);

            ExecutionStep step = k.Value switch {
                PromptStep prompt => new ExecutionPromptStep(
                    orgId: OrgId,
                    name: k.Key,
                    id: Guid.NewGuid(),
                    breakpoints: breakpoints,
                    state: prompt
                ),
                TaskStep task => new ExecutionTaskStep(
                    orgId: OrgId,
                    name: k.Key,
                    id: Guid.NewGuid(),
                    breakpoints: breakpoints,
                    state: task
                ),
                _ => throw new ArgumentException("Unsupported")
            };

            return step;
        }).ToList();

        ExecutionSteps = executionSteps;
        CurrentStep = ExecutionSteps.Find(s => s.Name == Workflow.Definition.StartAt);
        Init();
    }

    public void Init() {
        Console.WriteLine("We are initing");
        Console.Write(ExecutionSteps.Count);
        ExecutionSteps.ForEach(s => ExecutionStepsByName[s.Name] = s);
    }

    public void Run() {
        while (Tick()) {}
    }

    public bool Tick() {
        if (!Workflow.Definition.States.TryGetValue(CurrentStep!.Name, out var state))
            throw new Exception($"State {CurrentStep} not found in state definition!");

        if (!ExecutionStepsByName.TryGetValue(CurrentStep!.Name, out var ex)) {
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

    public Execution Respond(string state, string name, object? value) {
        if (!ExecutionStepsByName.TryGetValue(state, out var exState)) throw new Exception($"State {state} not found!");
        exState.Respond(name, value);
        return this;
    }

    public Execution CompleteTask(string state) {
        if (!ExecutionStepsByName.TryGetValue(state, out var exState)) throw new Exception($"State {state} not found!");

        if (exState is ExecutionTaskStep task) {
            task.Complete();
        }
        else throw new Exception($"State {state} is not a task!");
        return this;
    }

    private bool Continue(string next) {
        CurrentStep = ExecutionSteps.Find(s => s.Name == next);
        return true;
    }

    private static bool Hold() => false;

    private bool Succeed() {
        Status = ExecutionStatus.Succeeded;
        FinishedAt = DateTime.UtcNow;
        return false;
    }

    private bool Error() {
        Status = ExecutionStatus.Failed;
        return false;
    }

    private bool Fail() {
        Status = ExecutionStatus.Failed;
        return false;
    }

    public void RemoveBreakpoint(BreakPointRecord bp) {
        if (!ExecutionStepsByName.TryGetValue(bp.State, out var exState)) throw new Exception($"State {bp.State} not found!");

        exState.RemoveBreakpoint(bp);
    }
}


public enum ExecutionStepStatus {
    Pending = 0,
    Running = 1,
    Succeeded = 2,
    Failed = 3,
}

public static class ExecutionStepStatusExtensions {
    public static bool IsTerminal(this ExecutionStepStatus status) =>
        status == ExecutionStepStatus.Succeeded || status == ExecutionStepStatus.Failed;
}

public abstract class ExecutionPrompt {
    public ushort
    Id { get; init; }
    public abstract PromptType
    Type { get; }
    public required string
    Name { get; init; }
    public short
    ExecutionStateId { get; init; }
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
        if (value is not double s) throw new ArgumentException("Value must be bool");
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


public abstract class ExecutionStep {
    public Guid
    Id { get; protected set; } = Guid.NewGuid();
    public string
    Name { get; protected set; }
    public StepType
    Type { get; private set; }
    public int
    OrgId { get; protected set; }
    public ExecutionStepStatus
    Status { get; protected set; } = ExecutionStepStatus.Pending;
    public List<BreakPoint>
    BreakPoints { get; protected set; } = new();
    public List<ExecutionPrompt>
    Prompts { get; private set; } = new();
    public Execution?
    Execution { get; private set; }
    private AbstractStep?
    Step { get; set; }
    public string?
    NextStepName { get; private set; }
    public bool
    IsTerminal { get; private set; }
    public DateTime?
    StartedAt { get; set; }
    public DateTime?
    FinishedAt { get; set; }

    // Entity Framework constructor
    protected ExecutionStep(
        Guid id,
        string name,
        int orgId,
        StepType type,
        string? nextStepName,
        ExecutionStepStatus status)
    {
        Id = id;
        Name = name;
        OrgId = orgId;
        Type = type;
        NextStepName = nextStepName;
        Status = status;
    }

    public ExecutionStep(Guid id, int orgId, string name, AbstractStep state, List<BreakPoint> breakpoints)
        : this(orgId, name, state, breakpoints)
    {
        Id = id;
    }

    public ExecutionStep(int orgId, string name, AbstractStep step, List<BreakPoint> breakpoints) {
        OrgId = orgId;
        Name = name;
        Type = step.Type;
        Step = step;
        NextStepName = step.Next;
        BreakPoints = breakpoints;

        var responses = step.Prompts.Select(k => {
            var name = k.Key;
            var statePrompt = k.Value;
            ExecutionPrompt prompt = statePrompt switch {
                BooleanPrompt => new ExecutionPromptBool() { Name = name, ExecutionStep = this},
                TextPrompt => new ExecutionPromptText() { Name = name, ExecutionStep = this},
                ApprovalPrompt => new ExecutionPromptApproval() { Name = name, ExecutionStep = this},
                _ => throw new ArgumentException("Unsupported")
            };
            return prompt;
        }).ToList();

        Prompts = responses;
    }

    public bool IsSatisfyingPrompts() =>
        Prompts.Count == 0 || Prompts.All(r => r.IsSatisfied);

    public abstract bool IsSatisfyingRequirements();
    protected abstract (ExecutionCommand, string?) _Tick(AbstractStep state);

    public (ExecutionCommand, string?) Tick(AbstractStep state) {
        if (BreakPoints.Exists(b => b.State == Name && b.Status == Status))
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
        Respond(response.Name, value);
    }

    public void Respond(string name, object? value, bool replace = false) {
        var oldResp = Prompts.Find(r => r.Name == name)
        ?? throw new Exception("Response not found!");

        if (oldResp.IsSatisfied && !replace) return;
        oldResp.SetValue(value);
    }

    public void RemoveBreakpoint(BreakPointRecord bp) {
        BreakPoints.RemoveAll(b => b.State == bp.State && b.Status == bp.Status);
    }
}

public class ExecutionPromptStep : ExecutionStep {
    // Entity Framework constructor
    private ExecutionPromptStep(
        Guid id,
        string name,
        int orgId,
        StepType type,
        string? nextStepName,
        ExecutionStepStatus status
    ) : base(id, name, orgId, type, nextStepName, status) {}

    public ExecutionPromptStep(Guid id, int orgId, string name, List<BreakPoint> breakpoints, PromptStep state)
        : base(id, orgId, name, state, breakpoints) {}


    public override bool IsSatisfyingRequirements() =>
        IsSatisfyingPrompts();

    protected override (ExecutionCommand, string?) _Tick(AbstractStep state) {
        if (IsSatisfyingRequirements()) {
            Status = ExecutionStepStatus.Succeeded;
            FinishedAt = DateTime.UtcNow;
            var command = state.IsTerminal ? ExecutionCommand.Succeed : ExecutionCommand.Continue;
            return (command, NextStepName);
        }
        else return (ExecutionCommand.Hold, null);
    }
}

public class ExecutionTaskStep : ExecutionStep {
    public bool IsComplete { get; private set; }
    // Entity Framework constructor
    private ExecutionTaskStep(
        Guid id,
        string name,
        int orgId,
        StepType type,
        string? nextStepName,
        ExecutionStepStatus status
    ) : base(id, name, orgId, type, nextStepName, status) {}

    public ExecutionTaskStep(Guid id, int orgId, string name, List<BreakPoint> breakpoints, TaskStep state)
        : base(id, orgId, name, state, breakpoints) {}

    public override bool IsSatisfyingRequirements() =>
        IsSatisfyingPrompts() && IsComplete;

    protected override (ExecutionCommand, string?) _Tick(AbstractStep state) {
        if (IsSatisfyingRequirements()) {
            Status = ExecutionStepStatus.Succeeded;
            FinishedAt = DateTime.UtcNow;
            var command = state.IsTerminal ? ExecutionCommand.Succeed : ExecutionCommand.Continue;
            return (command, NextStepName);
        }
        else return (ExecutionCommand.Hold, null);
    }

    public void Complete() {
        IsComplete = true;
    }
}

// public class ExecutionStep {
//     public short
//     Id { get; private set; }
//     public string
//     Name { get; private set; }
//     public int
//     OrgId { get; private set; }
//     public ExecutionStepStatus
//     Status { get; private set; } = ExecutionStepStatus.Pending;
//     public List<BreakPoint>
//     BreakPoints { get; private set; } = new();
//     public List<ExecutionPrompt>
//     Prompts { get; private set; } = new();
//     public Execution?
//     Execution { get; private set; }
//     private AbstractStep?
//     Step { get; set; }
//     public StepType
//     Type { get; private set; }
//     public DateTime?
//     StartedAt { get; set; }
//     public DateTime?
//     FinishedAt { get; set; }

//     // Entity Framework constructor
//     private ExecutionStep(
//         short id,
//         string name,
//         int orgId,
//         StepType type,
//         ExecutionStepStatus status
//     ) {
//         Id = id;
//         Name = name;
//         OrgId = orgId;
//         Type = type;
//         Status = status;
//     }

//     public ExecutionStep(short id, int orgId, string name, AbstractStep state, List<BreakPoint> breakpoints)
//         : this(orgId, name, state, breakpoints)
//     {
//         Id = id;
//     }

//     public ExecutionStep(int orgId, string name, AbstractStep step, List<BreakPoint> breakpoints) {
//         OrgId = orgId;
//         Name = name;
//         Type = step.Type;
//         Step = step;
//         BreakPoints = breakpoints;

//         var responses = step.Prompts.Select(k => {
//             var name = k.Key;
//             var statePrompt = k.Value;
//             ExecutionPrompt prompt = statePrompt switch {
//                 BooleanPrompt => new ExecutionPromptBool() { Name = name, ExecutionStep = this},
//                 TextPrompt => new ExecutionPromptText() { Name = name, ExecutionStep = this},
//                 ApprovalPrompt => new ExecutionPromptApproval() { Name = name, ExecutionStep = this},
//                 _ => throw new ArgumentException("Unsupported")
//             };
//             return prompt;
//         }).ToList();

//         Prompts = responses;
//     }

//     public (ExecutionCommand, string?) Tick(AbstractStep state) {
//         if (BreakPoints.Exists(b => b.State == Name && b.Status == Status))
//             return (ExecutionCommand.Hold, null);

//         if (Status == ExecutionStepStatus.Pending) {
//             Status = ExecutionStepStatus.Running;
//             StartedAt = DateTime.UtcNow;
//         }

//         if (!IsSatisfyingRequirements())
//             return (ExecutionCommand.Hold, null);

//         Status = ExecutionStepStatus.Succeeded;
//         FinishedAt = DateTime.UtcNow;

//         var command = state.IsTerminal ? ExecutionCommand.Succeed : ExecutionCommand.Continue;

//         return (command, state.Next);
//     }

//     public bool IsSatisfyingRequirements() =>
//         (Prompts.Count == 0 || Prompts.All(r => r.IsSatisfied))
//         && (Type != StepType.Task || Status != ExecutionStepStatus.Running);

//     public void Respond(short responseId, object? value, bool replace = false) {
//         var response = Prompts.Find(r => r.Id == responseId);
//         if (response is null) throw new Exception("Response not found!");
//         Respond(response.Name, value);
//     }

//     public void Respond(string name, object? value, bool replace = false) {
//         var oldResp = Prompts.Find(r => r.Name == name)
//         ?? throw new Exception("Response not found!");

//         if (oldResp.IsSatisfied && !replace) return;
//         oldResp.SetValue(value);
//     }

//     public void RemoveBreakpoint(BreakPointRecord bp) {
//         BreakPoints.RemoveAll(b => b.State == bp.State && b.Status == bp.Status);
//     }
// }