using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

using StepWise.Prose;
using StepWise.Data.Interceptors;

namespace StepWise.Data.Models;

[Table("Docs")]
public class Doc {
    public Guid
    Id { get; init; } = Guid.NewGuid();

    public Organization?
    Org { get; init; }
    [Required]public required int OrgId { get; set; }

    public Workspace?
    Workspace { get; set; }
    public int WorkspaceId { get; set; }

    public ApplicationUser?
    User { get; init; }
    [Required]public required Guid UserId { get; init; }

    public List<DocCommit>
    Commits { get; init; } = null!;

    public List<DocAttachment>
    Attachments { get; } = new List<DocAttachment>();

    public List<DocSnapshot>
    Snapshots { get; } = new();

    [NotMapped]
    public int
    Version => Commits.LastOrDefault()?.Version ?? Snapshots.LastOrDefault()?.Version ?? 0;

    [NotMapped]
    public DocSnapshot
    Snapshot => Snapshots.Last();
}

[Index(nameof(DocId), nameof(IsPublished), nameof(Version))]
[PrimaryKey(nameof(DocId), nameof(Version))]
public class DocSnapshot {
    public Doc? Doc { get; init; }
    public Guid
    DocId { get; init; }
    public int
    Version { get; init; }
    public bool
    IsPublished { get; set; }
    public required JsonElement
    DocJson { get; init; }
}

[Index(nameof(Ref), IsUnique = true)]
[PrimaryKey(nameof(DocId), nameof(Version))]
public class DocCommit : ICommit {
    public ApplicationUser?
    User { get; init; }
    [Required]public required Guid UserId { get; init; }

    public int
    Version { get; init; }

    public required string
    Ref { get; init; }

    [Column(TypeName="jsonb")]
    public JsonElement
    Steps { get; init; }

    [JsonPropertyName("docId")]
    public required Guid
    DocId { get; init; }

    public Doc?
    Doc { get; init; }
}


public class DocAttachment {
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public required Guid
    Id { get; init; } = Guid.NewGuid();

    public required Guid DocId { get; init; }
    public Doc?
    Doc { get; init; }

    public required int OrgId { get; set; }
    public Organization?
    Org { get; init; }

    public required Guid UserId { get; init; }
    public ApplicationUser?
    User { get; init; }

    public required Guid FileId { get; init; }
    public required Blob
    File { get; init; }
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