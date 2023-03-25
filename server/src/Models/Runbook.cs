using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace StepWise.Data.Models;

[Index(nameof(OrgId))]
public class Runbook {
    [Required]public required int
    Id { get; set; }

    [Required]public required string
    Name { get; set;}

    public ApplicationUser?
    User { get; init; }
    [Required]public required Guid UserId { get; init; }

    public Org?
    Org { get; init; }
    [Required]public required int OrgId { get; set; }

    public Workspace?
    Workspace { get; init; }
    [Required]public required int WorkspaceId { get; set; }

    public required Doc
    Doc { get; init; }
    public int DocId { get; init; }
}