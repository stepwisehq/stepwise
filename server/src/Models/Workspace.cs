using System.ComponentModel.DataAnnotations;


namespace StepWise.Data.Models;

public class Workspace {
    public int
    Id { get; init; }

    public required string
    Name { get; set; }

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