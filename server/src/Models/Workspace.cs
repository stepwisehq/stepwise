using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;


namespace StepWise.Data.Models;

[Index(nameof(OrgId), nameof(Name), IsUnique = true)]
[Index(nameof(OrgId), nameof(Key), IsUnique = true)]
public class Workspace {
    public int
    Id { get; init; }

    [Column(TypeName = "citext")]
    public required string
    Name { get; set; }

    [Column(TypeName = "citext")]
    public required string
    Key { get; set; }

    public Organization?
    Org { get; init; }
    public int OrgId { get; set; }

    public bool
    IsDefault { get; set; } = false;

    public required ItemContainer
    RunbookContainer { get; set; }
    public Guid RunbookContainerId { get; set; }

    public void AddRunbook(Runbook runbook) {
        runbook.Workspace = this;
        if (runbook.Doc is not null) runbook.Doc.Workspace = this;
        runbook.ItemContainer = RunbookContainer;
    }

    public DateTime
    CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime?
    UpdatedAt { get; set; }
}