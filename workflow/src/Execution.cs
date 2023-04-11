using System.Collections.Generic;


namespace StepWise.Orchestration;

public enum ExecutionStatus {
    Pending = 0,
    Running = 1,
    Success = 2,
    Fail = 3,
}

public enum ExecutionResultStatus {
    Continue = 0,
    Fail = 1,
    Succeed = 2,
}

public record ExecutionResult {
    public required ExecutionResultStatus
    Status { get; init; }
    public string?
    Next { get; init; }
}

public class Execution {
    public required Workflow
    Workflow { get; init; }
    public Dictionary<string, ExecutionState>
    ExecutionStates { get; } = new();
    public required string
    CurrentState { get; set; }

    public void Tick() {
        if (!Workflow.States.TryGetValue(CurrentState, out var state))
            throw new Exception($"State {CurrentState} not found in state definition!");

        if (!ExecutionStates.TryGetValue(CurrentState, out var ex)) {
            ex = new() {
                Name = CurrentState
            };
            ExecutionStates[CurrentState] = ex;
        }

        var result = ex.Tick(state);

        result switch {
        (ExecutionResultStatus.Continue, not null): 
        }

        if (result.Next is not null) CurrentState = result.Next;
    }
}


public enum ExecutionStateStatus {
    Pending = 0,
    Running = 1,
    Success = 2,
    Fail = 3,
}

public class ExecutionPrompt<T> {
    public required string Name { get; init; }
    public T? Value;
}

public class ExecutionState {
    public required string Name { get; init; }
    public ExecutionStateStatus
    Status { get; set; } = ExecutionStateStatus.Pending;
    public Dictionary<string, ExecutionPrompt<object>>
    ExecutionPrompts { get; init; } = new();

    public (ExecutionResultStatus, string?) Tick(AbstractState state) {
        Status = ExecutionStateStatus.Success;
        return (ExecutionResultStatus.Continue, state.Next);
    }
}