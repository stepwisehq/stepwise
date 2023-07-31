namespace StepWise.Orchestration;

public enum ExecutionStatus {
    Running = 0,
    Succeeded = 1,
    Failed = 2,
    TimedOut = 3,
    Aborted = 4,
}

public readonly record struct BreakPointRecord(string State, ExecutionStepStatus Status);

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

public interface IBreakPoint {
    public string State { get; init; }
    public ExecutionStepStatus Status { get; init; }
}
