using System.ComponentModel.DataAnnotations;

using StepWise.Data.Models;
using StepWise.Orchestration;
using StepWise.Orchestration.Dto;

namespace StepWise.Dto;

public record RunbookCreateDto {
    [Required]public required string
    Name { get; init; }
    public Guid?
    ParentId { get; init; }
}

public record RunbookUpdateDto {
    public string?
    Name { get; init; }
}

public enum RunbookMoveOp {
    InsertInto,
    InsertBefore,
    InsertAfter
}

public record RunbookMoveDto {
    [Required]public required Guid
    TargetId { get; init; }
    [Required]public required RunbookMoveOp
    Operation { get; init; }
}

public record RunbookDto {
    [Required]public required Guid
    Id { get; init; }
    [Required]public required Guid?
    ParentId { get; init; }
    [Required]public required string
    Name { get; init; }
    [Required]public required int
    OrgId { get; init; }
    [Required]public required int
    WorkspaceId { get; init; }
    [Required]public required string
    Rank { get; init; }
    [Required]public required Guid
    DocId { get; init; }
    [Required]public required WorkflowRef
    WorkflowRef { get; init; }

    public static RunbookDto FromEntity(Runbook runbook) {
        return new RunbookDto {
            Id = runbook.Id,
            ParentId = runbook.ParentId,
            OrgId = runbook.OrgId,
            WorkspaceId = runbook.WorkspaceId,
            Rank = runbook.Rank,
            Name = runbook.Name,
            DocId = runbook.DocId,
            WorkflowRef = new() { Id = runbook.WorkflowId, Revision = runbook.WorkflowRevision }
        };
    }
}

public record RunbookExecutionDto {
    [Required]public Guid
    Id { get; init; }
    [Required]public int
    OrgId { get; init; }
    [Required]public Guid
    RunbookId { get; init; }

    [Required]public required AuthorDto
    Author { get; init; }

    [Required]public Guid
    DocId { get; init; }
    [Required]public int
    DocVersion { get; init; }

    [Required]public required WorkflowRef
    WorkflowRef { get; init; }

    [Required]public required Guid
    ExecutionId { get; init; }
    [Required]public required ExecutionStatus
    ExecutionStatus { get; init; }

    [Required]public DateTime
    CreatedAt { get; set; } = DateTime.UtcNow;
    [Required]public DateTime?
    UpdatedAt { get; set; } = DateTime.UtcNow;

    public static RunbookExecutionDto FromEntity(RunbookExecution ex) {
        return new RunbookExecutionDto {
            Id = ex.Id,
            OrgId = ex.OrgId,
            Author = ex.Execution.Author!.ToAuthorDto(),
            RunbookId = ex.RunbookId,
            DocId = ex.DocId,
            DocVersion = ex.DocVersion,
            WorkflowRef = new() {Id = ex.WorkflowId, Revision = ex.WorkflowRevision},
            ExecutionId = ex.ExecutionId,
            ExecutionStatus = ex.Execution.Status,
            CreatedAt = ex.CreatedAt,
            UpdatedAt = ex.UpdatedAt
        };
    }
}

public record RunbookFtsDto {
    [Required] public required int
    OrgId { get; init; }
    [Required] public required int
    WorkspaceId { get; init; }
    [Required]public required string
    Name { get; init; }
    [Required]public required Guid
    RunbookId { get; init; }
    [Required]public required string
    Text { get; init; }

    public static RunbookFtsDto FromEntity(RunbookFts fts) {
        return new RunbookFtsDto {
            OrgId = fts.OrgId,
            WorkspaceId = fts.WorkspaceId,
            Name = fts.Name,
            RunbookId = fts.RunbookId,
            Text = fts.DocString
        };
    }
}