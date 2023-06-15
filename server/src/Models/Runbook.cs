using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using StepWise.Data.Extensions;
using StepWise.Server.Orchestration;

namespace StepWise.Data.Models;

[Index(nameof(OrgId))]
public class Runbook : IRankable {
    [Required]public required int
    Id { get; set; }

    [Required]public required string
    Name { get; set;}

    public ApplicationUser?
    User { get; init; }
    [Required]public required Guid UserId { get; init; }

    public Organization?
    Org { get; init; }
    [Required]public required int OrgId { get; set; }

    public Workspace?
    Workspace { get; init; }
    [Required]public required int WorkspaceId { get; set; }

    public string
    Rank { get; set; }
    public Guid
    RankContainerId { get; set; }

    public required Doc
    Doc { get; init; }
    public int DocId { get; init; }

    public required Workflow
    Workflow { get; init; }
    public Guid WorkflowId { get; init; }
    public int WorkflowRevision { get; init; }
}