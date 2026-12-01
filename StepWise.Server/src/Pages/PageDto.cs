using System.ComponentModel.DataAnnotations;
using StepWise.Data.Models;
using StepWise.Orchestration;
using StepWise.Orchestration.Dto;

namespace StepWise.Dto;

public record PageCreateDto {
    [Required]public required string
    Name { get; init; }
    public Guid?
    ParentId { get; init; }
    public bool
    IsRunbook { get; init; }
}

public record PageUpdateDto {
    public string?
    Name { get; init; }
}

public enum PageMoveOp {
    InsertInto,
    InsertBefore,
    InsertAfter
}

public record PageMoveDto {
    [Required]public required Guid
    TargetId { get; init; }
    [Required]public required PageMoveOp
    Operation { get; init; }
}

public record DocRefDto {
    [Required]public required Guid
    Id { get; init; }
    [Required]public required int
    Version { get; init; }
}

public record PagePublicationDto {
    [Required]public required Guid
    Id { get; init; }
    [Required]public required DocRefDto
    Doc { get; init; }
    public WorkflowRef?
    WorkflowRef { get; init; }
    [Required]public required DateTime
    PublishedAt { get; init; }

    public static PagePublicationDto FromEntity(PagePublication publication) => new() {
        Id = publication.Id,
        Doc = new() { Id = publication.DocId, Version = publication.DocVersion },
        WorkflowRef = publication.WorkflowId is Guid workflowId && publication.WorkflowRevision is int revision
            ? new() { Id = workflowId, Revision = revision }
            : null,
        PublishedAt = publication.PublishedAt,
    };
}

public record PageDto {
    [Required]public required Guid
    Id { get; init; }
    public Guid?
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
    public WorkflowRef?
    WorkflowRef { get; init; }
    public PagePublicationDto?
    CurrentPublication { get; init; }
    [Required]public required bool
    IsRunbook { get; init; }

    public static PageDto FromEntity(Page page) => new() {
        Id = page.Id,
        ParentId = page.ParentId,
        OrgId = page.OrgId,
        WorkspaceId = page.WorkspaceId,
        Rank = page.Rank!,
        Name = page.Name,
        DocId = page.DocId,
        WorkflowRef = page.WorkflowId is Guid workflowId ? new() { Id = workflowId, Revision = 0 } : null,
        CurrentPublication = page.CurrentPublication is null ? null : PagePublicationDto.FromEntity(page.CurrentPublication),
        IsRunbook = page.WorkflowId is not null,
    };
}

public record RunbookExecutionDto {
    [Required]public required Guid
    Id { get; init; }
    [Required]public required int
    OrgId { get; init; }
    [Required]public required Guid
    PageId { get; init; }
    [Required]public required Guid
    PublicationId { get; init; }

    [Required]public required AuthorDto
    Author { get; init; }

    [Required]public required Guid
    DocId { get; init; }
    [Required]public required int
    DocVersion { get; init; }

    [Required]public required WorkflowRef
    WorkflowRef { get; init; }

    [Required]public required Guid
    ExecutionId { get; init; }
    [Required]public required RunStatus
    ExecutionStatus { get; init; }

    [Required]public required DateTime
    CreatedAt { get; init; }
    public DateTime?
    UpdatedAt { get; init; }

    public static RunbookExecutionDto FromEntity(RunbookExecution execution) {
        var publication = execution.Publication;
        return new() {
            Id = execution.Id,
            OrgId = execution.OrgId,
            Author = execution.Run.Author!.ToAuthorDto(),
            PageId = execution.PageId,
            PublicationId = execution.PublicationId,
            DocId = publication.DocId,
            DocVersion = publication.DocVersion,
            WorkflowRef = new() { Id = publication.WorkflowId!.Value, Revision = publication.WorkflowRevision!.Value },
            ExecutionId = execution.RunId,
            ExecutionStatus = execution.Run.Status,
            CreatedAt = execution.CreatedAt,
            UpdatedAt = execution.UpdatedAt,
        };
    }
}

public record PageFtsDto {
    [Required]public required int
    OrgId { get; init; }
    [Required]public required int
    WorkspaceId { get; init; }
    [Required]public required string
    Name { get; init; }
    [Required]public required Guid
    PageId { get; init; }
    [Required]public required string
    Text { get; init; }
    [Required]public required bool
    IsRunbook { get; init; }
    // Cosine similarity (0–1) of the page's best-matching chunk; null when the page matched by keyword only.
    public double? Similarity { get; init; }

    public static PageFtsDto FromEntity(PageFts fts) => new() {
        OrgId = fts.OrgId,
        WorkspaceId = fts.WorkspaceId,
        Name = fts.Name,
        PageId = fts.PageId,
        Text = fts.DocString,
        IsRunbook = fts.IsRunbook,
    };
}
