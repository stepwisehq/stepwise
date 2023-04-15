using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;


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
    public ulong Id { get; init; }
    public required string State { get; init; }
    public ExecutionStateStatus Status { get; init; } = ExecutionStateStatus.Pending;
}

public class Execution {
    public ulong
    Id { get; set; }
    public required int
    OrgId { get; set; }
    public ExecutionStatus
    Status { get; set; } = ExecutionStatus.Running;
    public required Workflow
    Workflow { get; init; }
    public required string
    CurrentState { get; set; }
    public List<ExecutionState>
    ExecutionStates {
        get => _executionStates;
        init {
            _executionStates = value;
            value.ForEach(e => ExecutionStatesByName.Add(e.Name, e));
        }
    }
    public Dictionary<string, ExecutionState>
    ExecutionStatesByName { get; } = new();
    public List<BreakPoint>
    BreakPoints {
        get => _breakPointsByState.Select(bp => new BreakPoint() {State = bp.State, Status = bp.Status}).ToList();
        init {
            value.ForEach(b => _breakPointsByState.Add(new(b.State, b.Status)));
        }
    }

    private readonly List<ExecutionState>
    _executionStates = new();
    private readonly HashSet<BreakPointRecord>
    _breakPointsByState = new();

    public void Run() {
        while (Tick()) {}
    }

    public bool Tick() {
        if (!Workflow.States.TryGetValue(CurrentState, out var state))
            throw new Exception($"State {CurrentState} not found in state definition!");

        if (!ExecutionStatesByName.TryGetValue(CurrentState, out var ex)) {
            ex = new() {
                Name = CurrentState,
                OrgId = OrgId,
                State = state,
                BreakPoints = _breakPointsByState
            };
            ExecutionStatesByName[CurrentState] = ex;
        }

        var result = ex.Tick(state);

        return result switch {
            (ExecutionCommand.Continue, not null) => Continue(result.Item2),
            (ExecutionCommand.Hold, _) => Hold(),
            (ExecutionCommand.Succeed, _) => Succeed(),
            (ExecutionCommand.Error, _) => Error(),
            (ExecutionCommand.Fail, _) => Fail(),
            _ => throw new Exception("Unsupported state")
        };
    }

    public void Respond(string state, string name, object value) {
        if (!ExecutionStatesByName.TryGetValue(state, out var exState)) return;
        if (!exState.State.Prompts.TryGetValue(name, out var prompt)) return;

    }

    private bool Continue(string next) {
        CurrentState = next;
        return true;
    }

    private static bool Hold() => false;

    private bool Succeed() {
        Status = ExecutionStatus.Succeeded;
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
        _breakPointsByState.Remove(bp);
    }
}


public enum ExecutionStateStatus {
    Pending = 0,
    Running = 1,
    Succeeded = 2,
    Failed = 3,
}

public abstract class ExecutionPrompt {
    public ulong
    Id { get; init; }
    public abstract PromptType
    Type { get; }
    public required string
    Name { get; init; }
    public ulong
    ExecutionStateId { get; init; }
}

public abstract class ExecutionPrompt<TValue>: ExecutionPrompt {
    public abstract TValue Value { get; init; }
}

public class ExecutionPromptBool : ExecutionPrompt<bool?> {
    public override PromptType
    Type => PromptType.Boolean;
    public override bool? Value { get; init; }
}

public class ExecutionPromptText : ExecutionPrompt<string?> {
    public override PromptType
    Type => PromptType.Text;
    public override string? Value { get; init; }
}

public class ExecutionPromptNumber : ExecutionPrompt<double?> {
    public override PromptType
    Type => PromptType.Number;
    public override double? Value { get; init; }
}

public class ExecutionState {
    public ulong
    Id { get; set; }
    public required string
    Name { get; init; }
    public required int
    OrgId { get; set; }
    public ExecutionStateStatus
    Status { get; set; } = ExecutionStateStatus.Pending;
    public required AbstractState
    State { get; init; }
    public HashSet<BreakPointRecord>
    BreakPoints { get; init; } = new();
    public List<ExecutionPrompt>
    Prompts { get; init; } = new();
    // public Dictionary<string, ExecutionPrompt<object>>
    // ExecutionPrompts { get; init; } = new();


    public (ExecutionCommand, string?) Tick(AbstractState state) {
        if (BreakPoints.Contains(new(Name, Status)))
            return (ExecutionCommand.Hold, null);

        if (!IsSatisfyingPrompts())
            return (ExecutionCommand.Hold, null);

        Status = ExecutionStateStatus.Succeeded;

        var command = State.IsTerminal ? ExecutionCommand.Hold : ExecutionCommand.Continue;

        return (command, state.Next);
    }

    public bool IsSatisfyingPrompts() {
        var satisfied = true;
        foreach (var (key, val) in State.Prompts) {
            if (Prompts.All(p => p.Name != key)) {
                satisfied = false;
                break;
            }
        }
        return satisfied;
    }
}