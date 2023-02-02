using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Dynamic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace StepWise.Data;

public class StepWiseDbContext : IdentityDbContext
{

    public DbSet<Runbook> Runbooks { get; set; } = null!;
    public DbSet<Company> Companies { get; set; } = null!;

    public DbSet<RunbookCommit> RunbookCommits { get; set; } = null!;

    public StepWiseDbContext(DbContextOptions<StepWiseDbContext> options)
        : base(options)
    {
    }
}

public class Runbook {
    public int RunbookId { get; set; }
    public string? Name { get; set; }

    public List<RunbookCommit> Commits { get; set; } = new List<RunbookCommit>();
}

[Index(nameof(Reference), IsUnique = true)]
[PrimaryKey(nameof(RunbookId), nameof(Version))]
public class RunbookCommit {
    public int Version { get; set; }

    [JsonPropertyName("ref")]
    public required string Reference { get; set; }

    [JsonPropertyName("steps")]
    [Column(TypeName="jsonb")]
    public JsonElement Steps { get; set; }

    [JsonPropertyName("runbookId")]
    public required int RunbookId { get; set; }
    public Runbook? Runbook { get; set; }
}

public class Company {
    public int CompanyId { get; set; }
    public string? Name { get; set; }

}