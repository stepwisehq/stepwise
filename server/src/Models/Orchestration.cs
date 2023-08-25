using System.ComponentModel.DataAnnotations.Schema;
using StepWise.Orchestration;

namespace StepWise.Data.Models;


public class ExecutionAttachment {
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public required Guid
    Id { get; init; } = Guid.NewGuid();

    public required int OrgId { get; set; }
    public Organization?
    Org { get; init; }

    public required Guid ExecutionId { get; init; }
    public Execution?
    Execution { get; init; }

    public Guid? StepId { get; init; }
    public ExecutionStep? Step { get; init; }

    public required Guid UserId { get; init; }
    public ApplicationUser?
    User { get; init; }

    public required Guid FileId { get; init; }
    public required Blob
    File { get; init; }
}