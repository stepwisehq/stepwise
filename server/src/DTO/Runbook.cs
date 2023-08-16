using System.ComponentModel.DataAnnotations;

using StepWise.Data.Models;


namespace StepWise.Dto;

public record RunbookCreateDto {
    [Required]public required string
    Name { get; init; }
    public int?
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
    [Required]public required int
    TargetId { get; init; }
    [Required]public required RunbookMoveOp
    Operation { get; init; }
}

public record RunbookDto {
    [Required]public required int
    Id { get; init; }
    [Required]public required int?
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
    Workflow { get; init; }

    public static RunbookDto FromEntity(Runbook runbook) {
        return new RunbookDto {
            Id = runbook.Id,
            ParentId = runbook.ParentId,
            OrgId = runbook.OrgId,
            WorkspaceId = runbook.WorkspaceId,
            Rank = runbook.Rank,
            Name = runbook.Name,
            DocId = runbook.DocId,
            Workflow = new() { Id = runbook.WorkflowId, Revision = runbook.WorkflowRevision }
        };
    }
}

public record RunbookFtsDto {
    [Required]public required string
    Name { get; init; }
    [Required]public required int
    RunbookId { get; init; }
    [Required]public required string
    Text { get; init; }

    public static RunbookFtsDto FromEntity(RunbookFts fts) {
        return new RunbookFtsDto {
            Name = fts.Name,
            RunbookId = fts.RunbookId,
            Text = fts.DocString
        };
    }
}