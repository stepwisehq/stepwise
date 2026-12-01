using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using NpgsqlTypes;
using StepWise.Data.Extensions;
using StepWise.Data.Models.Intefaces;
using StepWise.Orchestration;

namespace StepWise.Data.Models;

[Index(nameof(Rank))]
[Index(nameof(OrgId))]
public class Page : IRankable, IParentable<Guid, Guid?>, ITemporal {
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Page? Parent { get; set; }
    public Guid? ParentId { get; set; }
    [Required] public required string Name { get; set; }
    public ApplicationUser? Author { get; init; }
    [Required] public required Guid AuthorId { get; init; }
    public Organization? Org { get; init; }
    [Required] public required int OrgId { get; set; }
    public Workspace? Workspace { get; set; }
    public int WorkspaceId { get; set; }
    public string? Rank { get; set; }
    public Guid RankContainerId { get; set; }
    public ItemContainer? ItemContainer { get; set; }
    public Guid ItemContainerId { get; set; }
    public required Doc Doc { get; init; }
    public Guid DocId { get; init; }
    public Workflow? Workflow { get; init; }
    public Guid? WorkflowId { get; init; }
    public Guid? CurrentPublicationId { get; set; }
    public PagePublication? CurrentPublication { get; set; }
    public List<PagePublication> Publications { get; init; } = [];
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

public class PagePublication {
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public int OrgId { get; init; }
    public Organization? Org { get; init; }
    public Guid PageId { get; init; }
    public required Page Page { get; init; }
    public Guid DocId { get; init; }
    public int DocVersion { get; init; }
    public required DocSnapshot DocSnapshot { get; init; }
    public Guid? WorkflowId { get; init; }
    public int? WorkflowRevision { get; init; }
    public WorkflowRevision? Workflow { get; init; }
    public Guid PublishedById { get; init; }
    public ApplicationUser? PublishedBy { get; init; }
    public DateTime PublishedAt { get; init; } = DateTime.UtcNow;
}

[Table("runbook_executions")]
public class RunbookExecution : ITemporal {
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Organization? Org { get; init; }
    public required int OrgId { get; init; }
    public Guid PageId { get; init; }
    public Page? Page { get; init; }
    public Guid PublicationId { get; init; }
    public required PagePublication Publication { get; init; }
    public Guid RunId { get; init; }
    public required Run Run { get; init; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

public class PageFts : ITemporal {
    public Organization? Org { get; init; }
    public required int OrgId { get; init; }
    [Key] public Guid PageId { get; init; }
    public Page? Page { get; init; }
    public required Guid AuthorId { get; init; }
    public required List<Guid> ContributorIds { get; init; } = [];
    public required string Name { get; set; }
    public Workspace? Workspace { get; set; }
    public int WorkspaceId { get; init; }
    public required string DocString { get; init; }
    public int? IndexedDocVersion { get; init; }
    public bool IsRunbook { get; init; }
    public NpgsqlTsVector? SearchVector { get; init; }
    public required DateTime PageCreatedAt { get; set; }
    public required DateTime? PageUpdatedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
