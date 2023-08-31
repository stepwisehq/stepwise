using Microsoft.EntityFrameworkCore;
using StepWise.Orchestration;

namespace StepWise.Data.Models;

[Index(nameof(ExecutionId), nameof(StepId), nameof(FileId), IsUnique = true)]
public class ExecutionAttachment : Attachment {
    public required Guid ExecutionId { get; init; }
    public Execution?
    Execution { get; init; }

    public Guid? StepId { get; init; }
    public ExecutionStep? Step { get; init; }
}