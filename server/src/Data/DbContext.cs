using System.Globalization;

using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using EFCore.NamingConventions.Internal;

using StepWise.Data.Models.Interceptors;
using StepWise.Data.Models.Quartz;
using StepWise.Orchestration;
using StepWise.Data.Extensions;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using StepWise.Data.Models.Intefaces;
using System.Text.Json.Nodes;
using StepWise.Data.Converters;
using StepWise.Server.Data.Extensions;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;
using StepWise.Secrets;

namespace StepWise.Data.Models;

public class StepWiseDbContext :
        IdentityDbContext<ApplicationUser,
        IdentityRole<Guid>, Guid>,
        IDataProtectionKeyContext,
        IRankableDbContext<ItemContainer>
    {
    private static readonly InitInterceptor _initInterceptor = new ();
    internal bool InsideLINQPad => AppDomain.CurrentDomain.FriendlyName.StartsWith("LINQPad");

    public DbSet<StepWiseSystem>
    SWSystem { get; set; } = null!;

    public DbSet<Attachment>
    Attachments { get; set; } = null!;

    public DbSet<Organization>
    Orgs { get; set; } = null!;
    public DbSet<UserOrgMembership>
    UserOrgMemberships { get; set; } = null!;
    public DbSet<Workspace>
    Workspaces { get; set; } = null!;
    public DbSet<Runbook>
    Runbooks { get; set; } = null!;
    public DbSet<RunbookPublication>
    RunbookPublications { get; set; } = null!;
    public DbSet<RunbookRun>
    RunbookRuns { get; set; } = null!;
    public DbSet<RunbookFts>
    RunbookFts { get; set; } = null!;
    public DbSet<Doc>
    Docs { get; set; } = null!;
    public DbSet<DocSnapshot>
    DocSnapshots { get; set; } = null!;
    public DbSet<DocCommit>
    DocCommits { get; set; } = null!;
    public DbSet<DocAttachment>
    DocAttachments { get; set; } = null!;

    public DbSet<FtsRewrite>
    FtsRewrites { get; set; } = null!;

    public DbSet<Blob>
    Files { get; set; } = null!;
    public DbSet<LargeObjectBlob>
    LargeObjects { get; set; } = null!;

    public DbSet<ItemContainer>
    ItemContainers { get; set; } = null!;

    public DbSet<Workflow>
    Workflows { get; set; } = null!;
    public DbSet<WorkflowRevision>
    WorkflowRevisions { get; set; } = null!;
    public DbSet<Run>
    Runs { get; set; } = null!;
    public DbSet<Step>
    RunSteps { get; set; } = null!;
    public DbSet<Input>
    RunInputs { get; set; } = null!;
    public DbSet<RunAttachment>
    RunAttachments { get; set; } = null!;
    public DbSet<RunData>
    RunData { get; set; } = null!;

    public DbSet<Job>
    Jobs { get; set; } = null!;


    public DbSet<Secret>
    Secrets { get; set; } = null!;

    public DbSet<JobDetail>
    QuartzJobDetails { get; set; } = null!;
    public DbSet<Trigger>
    QuartzTriggers { get; set; } = null!;
    public DbSet<SimpleTrigger>
    QuartzSimpleTriggers { get; set; } = null!;
    public DbSet<SimpropTrigger>
    QuartzSimpropTriggers { get; set; } = null!;
    public DbSet<CronTrigger>
    QuartzCronTriggers { get; set; } = null!;
    public DbSet<BlobTrigger>
    QuartzBlobTriggers { get; set; } = null!;
    public DbSet<QuartzCalendar>
    QuartzCalendars { get; set; } = null!;
    public DbSet<PausedTriggerGroup>
    QuartzPausedTriggerGroups { get; set; } = null!;
    public DbSet<FiredTrigger>
    QuartzFiredTriggers { get; set; } = null!;
    public DbSet<SchedulerState>
    QuartzSchedulerStates { get; set; } = null!;
    public DbSet<Quartz.Lock>
    QuartzLocks { get; set; } = null!;

    public DbSet<DataProtectionKey> DataProtectionKeys { get; set; }

    public StepWiseDbContext(DbContextOptions<StepWiseDbContext> options) : base(options) {
        ChangeTracker.StateChanged += UpdateTimestamps;
        ChangeTracker.Tracked += UpdateTimestamps;
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) {
        configurationBuilder
            .Properties<JsonNode>()
            .HaveColumnType("json")
            .HaveConversion<JsonNodeConverter>();

        configurationBuilder.Conventions.Add(_ => new PostgresSnakeCaseConvention());
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) {
        if (InsideLINQPad) {
            optionsBuilder.UseSnakeCaseNamingConvention();
            optionsBuilder.EnableSensitiveDataLogging (true);
            optionsBuilder.UseNpgsql(o => o.MapStepWiseEnums());
        }
    }

    protected override void OnModelCreating(ModelBuilder builder) {
        builder.HasPostgresExtension("citext");
        builder.HasPostgresExtension("btree_gin");
        builder.HasPostgresExtension("pg_trgm");
        base.OnModelCreating(builder);
        // MigrateTablenamesToPostgres(builder);

        builder.Entity<ApplicationUser>().ToTable("users");
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("user_claims");
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("user_logins");
        builder.Entity<IdentityUserToken<Guid>>().ToTable("user_tokens");
        builder.Entity<IdentityUserRole<Guid>>().ToTable("user_role_memberships");
        builder.Entity<IdentityRole<Guid>>().ToTable("user_roles");
        builder.Entity<IdentityRoleClaim<Guid>>().ToTable("user_role_claims");

        builder.Entity<ApplicationUser>()
            .HasMany(u => u.Orgs)
            .WithMany()
            .UsingEntity<UserOrgMembership>();

        builder.Entity<DocSnapshot>()
            .HasOne(s => s.Doc)
            .WithMany(d => d.Snapshots)
            .HasForeignKey(s => s.DocId);

        builder.Entity<RunbookFts>()
            .HasGeneratedTsVectorColumn(
                p => p.SearchVector!,
                "english",  // Text search config
                p => new { p.Name, p.DocString })  // Included properties
            .HasIndex(p => new {p.OrgId, p.WorkspaceId, p.Name, p.AuthorId, p.ContributorIds, p.RunbookCreatedAt, p.RunbookUpdatedAt, p.SearchVector})
            .HasDatabaseName("ix_runbook_fts_search")
            .HasMethod("GIN")
            .HasOperators(null!, null!, "gin_trgm_ops", null!, null!, null!, null!, null!);

        // Convention names exceed Postgres's 63-char identifier limit
        builder.Entity<RunbookPublication>()
            .HasOne(p => p.DocSnapshot)
            .WithMany()
            .HasForeignKey("DocSnapshotDocId", "DocSnapshotVersion")
            .HasConstraintName("fk_runbook_publications_doc_snapshot");

        builder.Entity<RunbookPublication>()
            .HasIndex("DocSnapshotDocId", "DocSnapshotVersion")
            .HasDatabaseName("ix_runbook_publications_doc_snapshot");

        builder.Entity<FtsRewrite>()
            .Property(r => r.Target)
            .HasColumnType("tsquery")
            .HasConversion(
                v => EF.Functions.ToTsQuery(v),
                v => v.ToString());

        builder.Entity<FtsRewrite>()
            .Property(r => r.Substitute)
            .HasColumnType("tsquery")
            .HasConversion(
                v => EF.Functions.ToTsQuery(v),
                v => v.ToString());

        builder.Entity<FtsRewrite>()
            .HasIndex(r => r.Target)
            .HasMethod("GIST");

        builder.Entity<RunbookFts>().HasOne(r => r.Runbook).WithOne().HasForeignKey<RunbookFts>(r => r.RunbookId);


        builder.Entity<StepWiseSystem>().HasData(new StepWiseSystem {
            Id = 1,
            IsInitialized = false
        });

        new OrchestrationEntityConfiguration().Configure(builder);
        builder.ConfigureSecrets();
    }

    private void SeedStepWiseOrg(ModelBuilder builder) {
        Organization stepWise = new()
        {
            Id = 1,
            Name = "StepWise",
            Key = "stepwise",
            EmailDomain = "stepwise.dev",
        };

        Workspace workspace = new()
        {
            Id = 1,
            OrgId = 1,
            Name = "Default",
            Key = "default",
            RunbookContainer = new()
        };

        builder.Entity<Organization>().HasData(stepWise);
        builder.Entity<Workspace>().HasData(workspace);
    }

    private void SeedUsers(ModelBuilder builder) {
        var userId = new Guid("b74ddd14-6340-4840-95c2-db12554843e5");

        ApplicationUser user = new()
        {
            Id = userId,
            OrgId = 1,
            UserName = "admin@gmail.com",
            NormalizedUserName = "ADMIN@GMAIL.COM",
            Email = "admin@gmail.com",
            EmailConfirmed = true,
            LockoutEnabled = false,
            SecurityStamp = userId.ToString(),
        };

        IdentityUserClaim<Guid> claim = new () {
            Id = 1,
            UserId = userId,
            ClaimType = "org",
            ClaimValue = "1",
        };

        PasswordHasher<ApplicationUser> passwordHasher = new();
        user.PasswordHash = passwordHasher.HashPassword(user, "admin");

        builder.Entity<ApplicationUser>().HasData(user);
        builder.Entity<IdentityUserClaim<Guid>>().HasData(claim);
    }

    private void MigrateTablenamesToPostgres(ModelBuilder builder) {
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
                var tableName = property.DeclaringType.GetTableName();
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

    private static void UpdateTimestamps(object? sender, EntityEntryEventArgs e) {
        if (e.Entry.Entity is ITemporal entityWithTimestamps) {
            switch (e.Entry.State) {
                case EntityState.Modified:
                    entityWithTimestamps.UpdatedAt = DateTime.UtcNow;
                    Console.WriteLine($"Stamped for update: {e.Entry.Entity}");
                    break;
                case EntityState.Added:
                    entityWithTimestamps.CreatedAt = DateTime.UtcNow;
                    Console.WriteLine($"Stamped for insert: {e.Entry.Entity}");
                    break;
            }
        }
    }
}
