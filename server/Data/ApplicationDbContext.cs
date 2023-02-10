using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace StepWise.Data;

public class StepWiseDbContext : IdentityDbContext
{

    public DbSet<Runbook>
    Runbooks { get; set; } = null!;

    public DbSet<Company>
    Companies { get; set; } = null!;

    public DbSet<DocCommit>
    RunbookCommits { get; set; } = null!;

    public StepWiseDbContext(DbContextOptions<StepWiseDbContext> options)
        : base(options) {}
}

public class Runbook {
    [Required]public required int
    Id { get; set; }

    [Required]public required string
    Name { get; set; }

    public Doc
    Doc { get; set; } = new Doc();

    public int
    DocId { get; set; }
}

public class Doc {
    public int
    Id { get; set; }

    public List<DocCommit>
    Commits { get; set; } = new List<DocCommit>();
}

[Index(nameof(Reference), IsUnique = true)]
[PrimaryKey(nameof(DocId), nameof(Version))]
public class DocCommit {
    public int Version { get; set; }

    [JsonPropertyName("ref")]
    public required string
    Reference { get; set; }

    [JsonPropertyName("steps")]
    [Column(TypeName="jsonb")]
    public JsonElement
    Steps { get; set; }

    [JsonPropertyName("docId")]
    public required int 
    DocId { get; set; }

    public Doc?
    Doc { get; set; }
}

public class Company {
    public int Id { get; set; }
    
    [Required]public required string
    Name { get; set; }
}