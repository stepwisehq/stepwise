using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

using EFCore.NamingConventions.Internal;

using StepWise.Data.Models;

namespace StepWise.Data;

public class StepWiseDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    public DbSet<Runbook>
    Runbooks { get; set; } = null!;

    public DbSet<Company>
    Companies { get; set; } = null!;

    public DbSet<Doc>
    Docs { get; set; } = null!;

    public DbSet<DocCommit>
    DocCommits { get; set; } = null!;

    public StepWiseDbContext(DbContextOptions<StepWiseDbContext> options)
        : base(options) {}

    protected override void OnModelCreating(ModelBuilder builder) {
        base.OnModelCreating(builder);
        MigrateTablenamesToPostgres(builder);
        SeedUsers(builder);
    }

    private void SeedUsers(ModelBuilder builder) {
        ApplicationUser user = new()
        {  
            Id = new Guid("b74ddd14-6340-4840-95c2-db12554843e5"),  
            UserName = "admin",  
            Email = "admin@gmail.com",  
            LockoutEnabled = false,  
            PhoneNumber = "1234567890"  
        };  

        PasswordHasher<ApplicationUser> passwordHasher = new();  
        passwordHasher.HashPassword(user, "admin");  

        builder.Entity<ApplicationUser>().HasData(user);  
    }

    private void MigrateTablenamesToPostgres(ModelBuilder builder)
        {
            var rewriter = new SnakeCaseNameRewriter(CultureInfo.InvariantCulture);

            var rewriteName = (string? name) => {
                return name == null ? name : rewriter.RewriteName(name);
            };

            foreach (var entity in builder.Model.GetEntityTypes()) {
                // if (!entity.Name.StartsWith("Microsoft.AspNetCore")) continue;

                // Replace table names
                entity.SetTableName(rewriteName(entity.GetTableName()));

                // Replace column names
                foreach (var property in entity.GetProperties())
                {
                    var tableName = property.DeclaringEntityType.GetTableName();
                    if (tableName == null) continue;
                    var columnName = property.GetColumnName(StoreObjectIdentifier.Table(tableName, null));
                    property.SetColumnName(rewriteName(columnName));
                }

                foreach (var key in entity.GetKeys())
                {
                    key.SetName(rewriteName(key.GetName()));
                }

                foreach (var key in entity.GetForeignKeys())
                {
                    key.SetConstraintName(rewriteName(key.GetConstraintName()));
                }

                foreach (var index in entity.GetIndexes())
                {
                    index.SetDatabaseName(rewriteName(index.GetDatabaseName()));
                }
            }
        }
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

[Table("Docs")]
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