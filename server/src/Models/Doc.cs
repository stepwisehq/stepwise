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

    public List<DocCommit>
    Commits { get; set; } = new List<DocCommit>();
}

[Index(nameof(Ref), IsUnique = true)]
[PrimaryKey(nameof(DocId), nameof(Version))]
public class DocCommit : ICommit {
    public int Version { get; init; }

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

public class Company {
    public int Id { get; set; }
    
    [Required]public required string
    Name { get; set; }
}