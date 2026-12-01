using Microsoft.EntityFrameworkCore;
using StepWise.Orchestration;

namespace StepWise.Data.Models;

[Index(nameof(RunId), nameof(StepId), nameof(FileId), IsUnique = true)]
public class RunAttachment : Attachment {
    public required Guid RunId { get; init; }
    public Run?
    Run { get; init; }

    public Guid? StepId { get; init; }
    public Step? Step { get; init; }
}