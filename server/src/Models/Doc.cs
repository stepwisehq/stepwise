using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

using StepWise.Prose;
using StepWise.Data.Interceptors;
using StepWise.Prose.Model;
using StepWise.Prose.Transformation;
using StepWise.Data.Models.Intefaces;

namespace StepWise.Data.Models;

[Table("Docs")]
public class Doc {
    public Guid
    Id { get; init; } = Guid.NewGuid();
    public Organization?
    Org { get; init; }
    public required int OrgId { get; set; }
    public Workspace?
    Workspace { get; set; }
    public int WorkspaceId { get; set; }
    public ApplicationUser?
    User { get; init; }
    public required Guid UserId { get; init; }
    public List<DocCommit>
    Commits { get; init; } = new();
    public List<DocAttachment>
    Attachments { get; } = new List<DocAttachment>();
    public List<DocSnapshot>
    Snapshots { get; } = new();

    public DateTime
    CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime?
    UpdatedAt { get; set; }

    [NotMapped]
    public int
    Version => Commits.LastOrDefault()?.Version ?? Snapshots.LastOrDefault()?.Version ?? 0;

    [NotMapped]
    public DocSnapshot
    Snapshot => Snapshots.Last();

    public DocSnapshot MakeSnapshot(Schema schema, bool publish) {
        var doc = Node.FromJSON(schema, NodeDto.FromJson(Snapshot.DocJson));

        HashSet<Guid> editorIds = new();

        Commits.ForEach(c => editorIds.Add(c.UserId));

        var steps = Commits.SelectMany(c =>
            c.Steps.EnumerateArray()
                .Select(s => StepDto.FromJson(s))
                .Select(s => Step.FromJSON(schema, s!))
                .ToList());

        var tr = new Transform(doc);
        foreach (var step in steps) {
            tr.MaybeStep(step);
        }

        var snapshot = new DocSnapshot {
            Version = Version,
            DocId = Id,
            IsPublished = publish,
            DocJson = tr.Doc.ToJSON().ToJsonElement(),
            EditorIds = editorIds.ToList()
        };
        Snapshots.Add(snapshot);
        return snapshot;
    }
}

[Index(nameof(DocId), nameof(IsPublished), nameof(Version))]
[PrimaryKey(nameof(DocId), nameof(Version))]
public class DocSnapshot : ITemporal {
    public Doc? Doc { get; init; }
    public Guid
    DocId { get; init; }
    public int
    Version { get; init; }
    public bool
    IsPublished { get; set; }
    public required JsonElement
    DocJson { get; init; }
    public List<Guid>
    EditorIds { get; init; } = new();

    public DateTime
    CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime?
    UpdatedAt { get; set; }
}

[Index(nameof(Ref), IsUnique = true)]
[PrimaryKey(nameof(DocId), nameof(Version))]
public class DocCommit : ICommit {
    public ApplicationUser?
    User { get; init; }
    public required Guid UserId { get; init; }

    public int
    Version { get; init; }

    public required string
    Ref { get; init; }

    [Column(TypeName="jsonb")]
    public JsonElement
    Steps { get; init; }

    public required Guid
    DocId { get; init; }

    public Doc?
    Doc { get; init; }

    public DateTime
    CreatedAt { get; set; } = DateTime.UtcNow;
}


public class DocAttachment : Attachment {
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public required Guid DocId { get; init; }
    public Doc?
    Doc { get; init; }
}

public static class DocExtensions {
    public static async Task<DocSnapshot> LockContent(this DbSet<Doc> docs, Doc doc) {
        var lockedSnapshot = await docs.Entry(doc).Collection(d => d.Snapshots).Query()
            .TagWith(UpdateTags.ForUpdate)
            .Where(s => s.DocId == doc.Id)
            .OrderBy(s => s.Version)
            .AsNoTracking()
            .FirstOrDefaultAsync()
            ?? throw new Exception("Unable to lock document without initial snapshot.");

        return lockedSnapshot;
    }
}