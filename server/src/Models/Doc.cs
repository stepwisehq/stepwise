using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

using StepWise.Prose;

namespace StepWise.Data.Models;

[Table("Docs")]
public class Doc {
    public int
    Id { get; set; }

    public Organization?
    Org { get; init; }
    [Required]public required int OrgId { get; set; }

    public Workspace?
    Workspace { get; init; }
    [Required]public required int WorkspaceId { get; set; }

    public ApplicationUser?
    User { get; init; }
    [Required]public required Guid UserId { get; init; }

    public List<DocCommit>
    Commits { get; init; } = null!;

    public List<DocAttachment>
    Attachments { get; } = new List<DocAttachment>();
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
    public required int
    DocId { get; init; }

    public Doc?
    Doc { get; init; }
}


public class DocAttachment {
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public required Guid
    Id { get; init; } = Guid.NewGuid();

    public required int DocId { get; init; }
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