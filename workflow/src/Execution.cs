using System.Collections.Generic;


namespace StepWise.Orchestration;


public enum ExecutionResultStatus {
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

public record ExecutionResult {
    public required ExecutionResultStatus
    Status { get; init; }
    public string?
    Next { get; init; }
}

public class BreakPoint {
    public required string State { get; init; }
}

public class Execution {
    public ExecutionStatus
    Status { get; set; } = ExecutionStatus.Running;
    public required Workflow
    Workflow { get; init; }
    public Dictionary<string, ExecutionState>
    ExecutionStates { get; } = new();
    public required string
    CurrentState { get; set; }

    private readonly Dictionary<string, BreakPoint>
    _breakPointsBySate = new();

    public Execution() {
        Workflow?.BreakPoints.ForEach(b => _breakPointsBySate.TryAdd(b.State, b));
    }

    public void Run() {
        while (Tick()) {}
    }

    public bool Tick() {
        if (!Workflow.States.TryGetValue(CurrentState, out var state))
            throw new Exception($"State {CurrentState} not found in state definition!");

        if (!ExecutionStates.TryGetValue(CurrentState, out var ex)) {
            ex = new() {
                Name = CurrentState,
                State = state
            };
            ExecutionStates[CurrentState] = ex;
        }

        var result = ex.Tick(state);

        return result switch {
            (ExecutionResultStatus.Continue, not null) => Continue(result.Item2),
            (ExecutionResultStatus.Hold, _) => Hold(),
            (ExecutionResultStatus.Succeed, _) => Succeed(),
            (ExecutionResultStatus.Error, _) => Error(),
            (ExecutionResultStatus.Fail, _) => Fail(),
            _ => throw new Exception("Unsupported state")
        };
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
}


public enum ExecutionStateStatus {
    Pending = 0,
    Running = 1,
    Succeeded = 2,
    Failed = 3,
}

public class ExecutionPrompt<T> {
    public required string Name { get; init; }
    public T? Value;
}

public class ExecutionState {
    public required string
    Name { get; init; }
    public ExecutionStateStatus
    Status { get; set; } = ExecutionStateStatus.Pending;
    public required AbstractState
    State { get; init; }
    public Dictionary<string, ExecutionPrompt<object>>
    ExecutionPrompts { get; init; } = new();

    public (ExecutionResultStatus, string?) Tick(AbstractState state) {
        Status = ExecutionStateStatus.Succeeded;

        var command = State.IsTerminal ? ExecutionResultStatus.Hold : ExecutionResultStatus.Continue;
        
        return (command, state.Next);
    }
}