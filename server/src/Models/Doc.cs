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

    public Org?
    Org { get; init; }
    [Required]public required int OrgId { get; set; }

    public Workspace?
    Workspace { get; init; }
    [Required]public required int WorkspaceId { get; set; }

    public ApplicationUser?
    User { get; init; }
    [Required]public required Guid UserId { get; init; }

    public List<DocCommit>
    Commits { get; set; } = new List<DocCommit>();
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
