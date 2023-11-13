

public enum TaskStatus {
    Created,
    Running,
    Succeeded,
    Failed,
}

public class WorkflowTask {
    public Guid Id = Guid.NewGuid();
    public TaskStatus Status { get; set; } = TaskStatus.Created;
}