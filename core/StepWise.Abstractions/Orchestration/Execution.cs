namespace StepWise.Orchestration;

public enum ExecutionStatus {
    Running = 0,
    Succeeded = 1,
    Failed = 2,
    TimedOut = 3,
    Aborted = 4,
}

public readonly record struct BreakPointRecord(string State, StepStatus Status);

public enum StepStatus {
    Pending = 0,
    Running = 1,
    Succeeded = 2,
    Failed = 3,
    Aborted = 4,
}

public static class StepStatusExtensions {
    public static bool IsTerminal(this StepStatus status) =>
        status == StepStatus.Succeeded || status == StepStatus.Failed;
}

public interface IBreakPoint {
    public string State { get; init; }
    public StepStatus Status { get; init; }
}
