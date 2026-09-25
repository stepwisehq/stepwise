using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using StepWise.Authorization;
using StepWise.Data.Models;
using StepWise.Services;

namespace StepWise.Runbooks;

public static class RunbooksFeature {
    public static IServiceCollection AddStepWiseRunbooks(this IServiceCollection services) {
        services.AddScoped<RunbookService>();
        services.AddScoped<RunbookSearchService>();
        services.AddSingleton<IAuthorizationHandler, RunbookListHandler>();
        services.AddSingleton<IAuthorizationHandler, RunbookCreateHandler>();
        services.AddSingleton<IAuthorizationHandler, RunbookAuthorizationHandler>();
        return services;
    }

    public static ModelBuilder ConfigureRunbooks(this ModelBuilder builder) {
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

        builder.Entity<RunbookFts>().HasOne(r => r.Runbook).WithOne().HasForeignKey<RunbookFts>(r => r.RunbookId);
        return builder;
    }
}
