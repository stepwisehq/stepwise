using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

using StepWise.Data.Models.Interceptors;
using StepWise.Data.Models.Quartz;
using StepWise.Orchestration;
using StepWise.Data.Extensions;
using NpgsqlTypes;
using Npgsql.NameTranslation;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using StepWise.Data.Models.Intefaces;
using System.Text.Json.Nodes;
using StepWise.Data.Converters;
using Npgsql;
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
    public DbSet<StepWise.Data.Models.Quartz.Lock>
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
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) {
        if (InsideLINQPad) {
            optionsBuilder.UseSnakeCaseNamingConvention();
            optionsBuilder.EnableSensitiveDataLogging (true);
            #pragma warning disable CS0618 // Type or member is obsolete
            NpgsqlConnection.GlobalTypeMapper.MapStepWiseEnums();
        }
    }

    protected override void OnModelCreating(ModelBuilder builder) {
        builder.HasPostgresExtension("citext");
        builder.HasPostgresExtension("btree_gin");
        builder.HasPostgresExtension("pg_trgm");
        base.OnModelCreating(builder);
        MigrateTablenamesToPostgres(builder);

        builder.Entity<ApplicationUser>()
            .HasMany(u => u.Orgs)
            .WithMany()
            .UsingEntity<UserOrgMembership>();

        builder.Entity<DocSnapshot>()
            .HasOne(s => s.Doc)
            .WithMany(d => d.Snapshots)
            .HasForeignKey(s => s.DocId);

        builder.Entity<DocAttachment>()
            .HasIndex(a => a.DocId)
            .HasDatabaseName("ix_attachments_doc_id");

        builder.Entity<DocAttachment>()
            .HasOne(a => a.Doc)
            .WithMany(d => d.Attachments)
            .HasForeignKey(a => a.DocId)
            .HasConstraintName("fk_attachments_docs_doc_id");

        builder.Entity<RunAttachment>()
            .HasIndex(a => a.StepId)
            .HasDatabaseName("ix_attachments_step_id");

        builder.Entity<RunAttachment>()
            .HasIndex(a => new { a.RunId, a.StepId, a.FileId })
            .IsUnique()
            .HasDatabaseName("ix_attachments_run_id_step_id_file_id");

        builder.Entity<RunAttachment>()
            .HasOne(a => a.Run)
            .WithMany()
            .HasForeignKey(a => a.RunId)
            .HasConstraintName("fk_attachments_runs_run_id");

        builder.Entity<RunAttachment>()
            .HasOne(a => a.Step)
            .WithMany()
            .HasForeignKey(a => a.StepId)
            .HasConstraintName("fk_attachments_run_steps_step_id");

        builder.Entity<RunbookPublication>()
            .HasOne(p => p.DocSnapshot)
            .WithMany()
            .HasForeignKey("DocSnapshotDocId", "DocSnapshotVersion")
            .HasConstraintName("fk_runbook_publications_doc_snapshots_doc_snapshot_doc_id_doc_snap");

        builder.Entity<RunbookFts>()
            .HasGeneratedTsVectorColumn(
                p => p.SearchVector!,
                "english",  // Text search config
                p => new { p.Name, p.DocString })  // Included properties
            .HasIndex(p => new {p.OrgId, p.WorkspaceId, p.Name, p.AuthorId, p.ContributorIds, p.RunbookCreatedAt, p.RunbookUpdatedAt, p.SearchVector})
            .HasMethod("GIN")
            .HasOperators(null!, null!, "gin_trgm_ops", null!, null!, null!, null!, null!);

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

        builder.Entity<RunbookFts>()
            .HasOne(r => r.Runbook)
            .WithOne()
            .HasForeignKey<RunbookFts>(r => r.RunbookId)
            .HasConstraintName("fk_runbook_fts_runbooks_runbook_id");


        builder.Entity<StepWiseSystem>().HasData(new StepWiseSystem {
            Id = 1,
            IsInitialized = false
        });

        new OrchestrationEntityConfiguration().Configure(builder);
        builder.ConfigureSecrets();
    }

    private static void MigrateTablenamesToPostgres(ModelBuilder builder) {
        var rewriter = new NpgsqlSnakeCaseNameTranslator();
        string? RewriteName(string? name) => name is null ? null : rewriter.TranslateTypeName(name);

        foreach (var entity in builder.Model.GetEntityTypes()) {
            if (entity.BaseType is null) {
                entity.SetTableName(RewriteName(entity.GetTableName()));
            }

            foreach (var property in entity.GetProperties()) {
                var tableName = property.DeclaringType.GetTableName();
                if (tableName is null) continue;

                var columnName = property.GetColumnName(StoreObjectIdentifier.Table(tableName, null));
                property.SetColumnName(RewriteName(columnName));
            }

            foreach (var key in entity.GetKeys()) {
                key.SetName(RewriteName(key.GetName()));
            }

            foreach (var foreignKey in entity.GetForeignKeys()) {
                foreignKey.SetConstraintName(RewriteName(foreignKey.GetConstraintName()));
            }

            foreach (var index in entity.GetIndexes()) {
                index.SetDatabaseName(RewriteName(index.GetDatabaseName()));
            }
        }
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
