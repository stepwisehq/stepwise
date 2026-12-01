using StepWise.Data.Models;

namespace StepWise.Orchestration;

public class Workflow {
    public Guid
    Id { get; init; } = Guid.CreateVersion7();
    public Organization?
    Org { get; init; }
    public required int
    OrgId { get; init; }
    public required Guid
    AuthorId { get; init; }
    public string?
    Name { get; set; }
    public List<WorkflowRevision>
    Revisions { get; init; } = new();

    public DateTime
    CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime?
    UpdatedAt { get; set; }
}

public class WorkflowRevision {
    public Workflow?
    Workflow { get; init; }
    public Guid
    WorkflowId { get; init; }
    public int
    Revision { get; init; } = 0;
    public Organization?
    Org { get; init; }
    public required int
    OrgId { get; init; }
    public required Guid
    AuthorId { get; init; }
    public string?
    Name { get; set; }
    public required WorkflowSpec
    Definition { get; set; }

    public DateTime
    CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime?
    UpdatedAt { get; set; }
}