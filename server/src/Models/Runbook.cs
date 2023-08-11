using System.ComponentModel.DataAnnotations;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using StepWise.Data.Extensions;
using StepWise.Data.Models.Intefaces;
using StepWise.Orchestration;

namespace StepWise.Data.Models;

[Index(nameof(Rank))]
[Index(nameof(OrgId))]
public class Runbook : IRankable, IParentable<Runbook, int, int?>, ITemporal {
    [Required]public int
    Id { get; init; }

    public Runbook?
    Parent { get; set; }
    public int? ParentId { get; set; }

    [Required]public required string
    Name { get; set;}

    public ApplicationUser?
    User { get; init; }
    [Required]public required Guid UserId { get; init; }

    public Organization?
    Org { get; init; }
    [Required]public required int OrgId { get; set; }

    public Workspace?
    Workspace { get; set; }
    public int WorkspaceId { get; set; }

    public string?
    Rank { get; set; }
    public Guid
    RankContainerId { get; set; }

    public ItemContainer?
    ItemContainer { get; set; }
    public Guid
    ItemContainerId { get; set; }

    public required Doc
    Doc { get; init; }
    public Guid DocId { get; init; }

    public required Workflow
    Workflow { get; init; }
    public Guid WorkflowId { get; init; }
    public int WorkflowRevision { get; init; }

    public DateTime
    CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime
    UpdatedAt { get; set; } = DateTime.UtcNow;
}