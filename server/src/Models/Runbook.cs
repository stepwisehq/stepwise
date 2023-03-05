using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace StepWise.Data.Models;

[Index(nameof(OrgId))]
public class Runbook {
    [Required]public required int
    Id { get; set; }

    [Required]public required string
    Name { get; set; }

    required public Org
    Org { get; init; }
    public int OrgId { get; set; }

    required public Org
    Workspace { get; init; }
    public int WorkspaceId { get; set; }

    public Doc
    Doc { get; set; } = new Doc();
    public int DocId { get; set; }
}