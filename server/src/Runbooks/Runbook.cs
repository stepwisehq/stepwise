using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using NpgsqlTypes;
using StepWise.Data.Extensions;
using StepWise.Data.Models.Intefaces;
using StepWise.Orchestration;

namespace StepWise.Data.Models;

[Index(nameof(Rank))]
[Index(nameof(OrgId))]
public class Runbook : IRankable, IParentable<Guid, Guid?>, ITemporal {
    public Guid
    Id { get; init; } = Guid.CreateVersion7();

    public Runbook?
    Parent { get; set; }
    public Guid? ParentId { get; set; }

    [Required]public required string
    Name { get; set;}

    public ApplicationUser?
    Author { get; init; }
    [Required]public required Guid AuthorId { get; init; }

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
    public DateTime?
    UpdatedAt { get; set; }
}

public class RunbookPublication : ITemporal {
    public Guid
    Id { get; init; }
    public Organization?
    Org { get; init; }
    public required int OrgId { get; set; }

    public required Runbook
    Runbook { get; init; }

    public required DocSnapshot
    DocSnapshot { get; init; }
    public Workflow?
    Workflow { get; init; }
    public Guid WorkflowId { get; init; }
    public int WorkflowRevision { get; init; }

    public DateTime
    CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime?
    UpdatedAt { get; set; }
}

[Table(name: "runbook_runs")]
public class RunbookRun : ITemporal {
    public Guid
    Id { get; init; }
    public Organization?
    Org { get; init; }
    public required int OrgId { get; set; }

    public Guid RunbookId { get; init; }
    public Runbook?
    Runbook { get; init; }

    public required Guid WorkflowId { get; init; }
    public required int WorkflowRevision { get; init; }

    [ForeignKey($"{nameof(DocId)}, {nameof(DocVersion)}")]
    public required DocSnapshot
    DocSnapshot { get; init; }
    public Guid DocId { get; init; }
    public int DocVersion { get; init; }

    public Guid RunId { get; init; }
    public required Run
    Run { get; init; }

    public DateTime
    CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime?
    UpdatedAt { get; set; }
}

public class RunbookFts : ITemporal {
    public Organization?
    Org { get; init; }
    public required int OrgId { get; set; }

    [Key]public Guid
    RunbookId { get; init; }
    public Runbook?
    Runbook { get; init; }

    public required Guid
    AuthorId { get; init; }

    public required List<Guid>
    ContributorIds { get; init; } = new ();

    public required string
    Name { get; set;}

    public Workspace?
    Workspace { get; set; }
    public int WorkspaceId { get; set; }

    public required string
    DocString { get; init; }

    public NpgsqlTsVector?
    SearchVector { get; init; }

    public required DateTime
    RunbookCreatedAt { get; set; }

    public required DateTime?
    RunbookUpdatedAt { get; set; }

    public DateTime
    CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime?
    UpdatedAt { get; set; }
}