using StepWise.Data.Models.Interceptors;

namespace StepWise.Server.Orchestration;


public enum ExecutionCommand {
    Hold = 0,
    Continue = 1,
    Error = 2,
    Succeed = 3,
    Fail = 4,
}

// RUNNING | SUCCEEDED | FAILED | TIMED_OUT | ABORTED
public enum ExecutionStatus {
    Running = 0,
    Succeeded = 1,
    Failed = 2,
    TimedOut = 3,
    Aborted = 4,
}

public readonly record struct BreakPointRecord(string State, ExecutionStateStatus Status);

public class BreakPoint {
    public required string State { get; init; }
    public ExecutionStateStatus Status { get; init; } = ExecutionStateStatus.Pending;
}

public class Execution : IHasInit {
    public long
    Id { get; set; }
    public int
    OrgId { get; private set; }
    public ExecutionStatus
    Status { get; private set; } = ExecutionStatus.Running;
    public Workflow
    Workflow { get; init; } = null!;
    public string
    CurrentState { get; private set; }
    public List<ExecutionState>
    ExecutionStates { get; init; } = new();
    public Dictionary<string, ExecutionState>
    ExecutionStatesByName { get; } = new();
    public List<BreakPoint>
    BreakPoints { get; init; } = new();

    public DateTime?
    StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime?
    FinishedAt { get; set; }


    // Entity Framework constructor
    private Execution(
        long id,
        int orgId,
        ExecutionStatus status,
        string currentState)
    {
        Id = id;
        OrgId = orgId;
        Status = status;
        CurrentState = currentState;
    }

    public Execution(int orgId, Workflow workflow) :
        this(orgId, workflow, new List<BreakPoint>()) {}

    public Execution(int orgId, Workflow workflow, List<BreakPoint> breakpoints) {
        OrgId = orgId;
        Workflow = workflow;
        CurrentState = Workflow.Definition.StartAt;
        BreakPoints = breakpoints;

        short stateId = 0;

        var executionStates = Workflow.Definition.States.Select(k => {
            stateId++;
            return new ExecutionState(
                id: stateId,
                name: k.Key,
                orgId: OrgId,
                state: k.Value,
                breakpoints: BreakPoints.FindAll(bp => bp.State == k.Key)
            );
        }).ToList();

        ExecutionStates = executionStates;
        Init();
    }

    public void Init() {
        Console.WriteLine("We are initing");
        Console.Write(ExecutionStates.Count);
        ExecutionStates.ForEach(s => ExecutionStatesByName[s.Name] = s);
    }

    public void Run() {
        while (Tick()) {}
    }

    public bool Tick() {
        if (!Workflow.Definition.States.TryGetValue(CurrentState, out var state))
            throw new Exception($"State {CurrentState} not found in state definition!");

        if (!ExecutionStatesByName.TryGetValue(CurrentState, out var ex)) {
            throw new Exception($"ExecutionState missing for {CurrentState}!");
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

    public void Respond(long stateId, short responseId, object value) {
        var exState = ExecutionStates.Find(e => e.Id == stateId);
        if (exState is null) throw new Exception($"State with Id {stateId} not found!");
        exState.Respond(responseId, value);
    }

    public void Respond(string state, string name, object? value) {
        if (!ExecutionStatesByName.TryGetValue(state, out var exState)) throw new Exception($"State {state} not found!");

        exState.Respond(name, value);
    }

    private bool Continue(string next) {
        CurrentState = next;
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
        if (!ExecutionStatesByName.TryGetValue(bp.State, out var exState)) throw new Exception($"State {bp.State} not found!");

        exState.RemoveBreakpoint(bp);
    }
}


public enum ExecutionStateStatus {
    Pending = 0,
    Running = 1,
    Succeeded = 2,
    Failed = 3,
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
    public required ExecutionState
    ExecutionState { get; init; }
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

public class ExecutionState {
    public short
    Id { get; private set; }
    public string
    Name { get; private set; }
    public int
    OrgId { get; private set; }
    public ExecutionStateStatus
    Status { get; private set; } = ExecutionStateStatus.Pending;
    public List<BreakPoint>
    BreakPoints { get; private set; } = new();
    public List<ExecutionPrompt>
    Prompts { get; private set; } = new();
    public Execution?
    Execution { get; private set; }
    private AbstractState?
    State { get; set; }
    public DateTime?
    StartedAt { get; set; }
    public DateTime?
    FinishedAt { get; set; }

    // Entity Framework constructor
    private ExecutionState(
        short id,
        string name,
        int orgId,
        ExecutionStateStatus status
    ) {
        Id = id;
        Name = name;
        OrgId = orgId;
        Status = status;
    }

    public ExecutionState(short id, int orgId, string name, AbstractState state, List<BreakPoint> breakpoints)
        : this(orgId, name, state, breakpoints)
    {
        Id = id;
    }

    public ExecutionState(int orgId, string name, AbstractState state, List<BreakPoint> breakpoints) {
        OrgId = orgId;
        Name = name;
        State = state;
        BreakPoints = breakpoints;

        List<ExecutionPrompt> responses = state.Prompts.Select(k => {
            var name = k.Key;
            var statePrompt = k.Value;
            ExecutionPrompt prompt = statePrompt switch {
                BooleanPrompt => new ExecutionPromptBool() { Name = name, ExecutionState = this},
                TextPrompt => new ExecutionPromptText() { Name = name, ExecutionState = this},
                ApprovalPrompt => new ExecutionPromptApproval() { Name = name, ExecutionState = this},
                _ => throw new ArgumentException("Unsupported")
            };
            return prompt;
        }).ToList();

        Prompts = responses;
    }

    public (ExecutionCommand, string?) Tick(AbstractState state) {
        if (BreakPoints.Exists(b => b.State == Name && b.Status == Status))
            return (ExecutionCommand.Hold, null);

        if (Status == ExecutionStateStatus.Pending) {
            Status = ExecutionStateStatus.Running;
            StartedAt = DateTime.UtcNow;
        }

        if (!IsSatisfyingPrompts())
            return (ExecutionCommand.Hold, null);

        Status = ExecutionStateStatus.Succeeded;
        FinishedAt = DateTime.UtcNow;

        var command = state.IsTerminal ? ExecutionCommand.Succeed : ExecutionCommand.Continue;

        return (command, state.Next);
    }

    public bool IsSatisfyingPrompts() {
        return Prompts.Count == 0 || Prompts.All(r => r.IsSatisfied);
    }

    public void Respond(short responseId, object? value, bool replace = false) {
        var response = Prompts.Find(r => r.Id == responseId);
        if (response is null) throw new Exception("Response not found!");
        Respond(response.Name, value);
    }

    public void Respond(string name, object? value, bool replace = false) {
        ExecutionPrompt? oldResp = Prompts.Find(r => r.Name == name);
        if (oldResp is null) throw new Exception("Response not found!");

        if (oldResp.IsSatisfied && !replace) return;
        oldResp.SetValue(value);
    }

    public void RemoveBreakpoint(BreakPointRecord bp) {
        BreakPoints.RemoveAll(b => b.State == bp.State && b.Status == bp.Status);
    }
}