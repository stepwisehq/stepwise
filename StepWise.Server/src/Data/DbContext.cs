using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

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
using StepWise.Search;
using StepWise.Auth;
using StepWise.ConnectedApps;
using StepWise.Organizations;
using StepWise.Documents;
using StepWise.Pages;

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
    public DbSet<Page>
    Pages { get; set; } = null!;
    public DbSet<PagePublication>
    PagePublications { get; set; } = null!;
    public DbSet<RunbookExecution>
    RunbookExecutions { get; set; } = null!;
    public DbSet<PageFts>
    PageFts { get; set; } = null!;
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
    public DbSet<SemanticEmbedding>
    SemanticEmbeddings { get; set; } = null!;
    public DbSet<SemanticEmbeddingChunk>
    SemanticEmbeddingChunks { get; set; } = null!;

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
            optionsBuilder.UseNpgsql(o => o.MapStepWiseEnums().UseVector());
        }
    }

    protected override void OnModelCreating(ModelBuilder builder) {
        builder.HasPostgresExtension("citext");
        builder.HasPostgresExtension("btree_gin");
        builder.HasPostgresExtension("pg_trgm");
        base.OnModelCreating(builder);

        builder.ConfigureAuth();
        builder.ConfigureConnectedApps();
        builder.ConfigureOrganizations();

        builder.ConfigureDocuments();
        builder.ConfigurePages();

        builder.ConfigureSearch();

        builder.Entity<StepWiseSystem>().HasData(new StepWiseSystem {
            Id = 1,
            IsInitialized = false
        });

        builder.ConfigureOrchestration();
        builder.ConfigureSecrets();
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
