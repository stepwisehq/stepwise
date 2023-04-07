namespace StepWise.Orchestration;

public enum ExecutionStatus {
    Pending = 0,
    Running = 1,
    Success = 2,
    Fail = 3,
}

public class Execution {
    public Workflow Workflow { get; init; }

    public Execution(Workflow workflow) {
        Workflow = workflow;
    }
}


public enum ExecutionStateStatus {
    Pending = 0,
    Running = 1,
    Success = 2,
    Fail = 3,
}

public interface IExecutionState {}

public class ExecutionTaskState : IExecutionState {

}