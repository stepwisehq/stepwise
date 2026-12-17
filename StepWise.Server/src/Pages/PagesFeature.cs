using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using StepWise.Authorization;
using StepWise.Data.Models;
using StepWise.Services;

namespace StepWise.Pages;

public static class PagesFeature {
    public const string PageViewEndpointName = "PageView";

    public static IServiceCollection AddStepWisePages(this IServiceCollection services) {
        services.AddScoped<PageService>();
        services.AddScoped<DocumentationProvisioner>();
        services.AddSingleton<IAuthorizationHandler, PageListHandler>();
        services.AddSingleton<IAuthorizationHandler, PageCreateHandler>();
        services.AddSingleton<IAuthorizationHandler, PageAuthorizationHandler>();
        return services;
    }

    public static IEndpointRouteBuilder MapPages(this IEndpointRouteBuilder endpoints) {
        endpoints.MapFallbackToFile("/{orgId:int}/{workspaceId:int}/{pageId:guid}", "index.html")
            .WithName(PageViewEndpointName);
        return endpoints;
    }

    // The named endpoint isn't available to LinkGenerator during database initialization.
    internal static string PageViewPath(Uri? uiBaseUrl, int orgId, int workspaceId, Guid pageId) =>
        $"{uiBaseUrl?.AbsolutePath.TrimEnd('/')}/{orgId}/{workspaceId}/{pageId}";

    public static ModelBuilder ConfigurePages(this ModelBuilder builder) {
        builder.Entity<PageFts>()
            .HasGeneratedTsVectorColumn(
                p => p.SearchVector!,
                "english",  // Text search config
                p => new { p.Name, p.DocString })  // Included properties
            .HasIndex(p => new {p.OrgId, p.WorkspaceId, p.Name, p.AuthorId, p.ContributorIds, p.PageCreatedAt, p.PageUpdatedAt, p.SearchVector})
            .HasDatabaseName("ix_page_fts_search")
            .HasMethod("GIN")
            .HasOperators(null!, null!, "gin_trgm_ops", null!, null!, null!, null!, null!);

        builder.Entity<Page>()
            .HasOne(page => page.CurrentPublication)
            .WithMany()
            .HasForeignKey(page => new { page.Id, page.CurrentPublicationId })
            .HasPrincipalKey(publication => new { publication.PageId, publication.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<PagePublication>()
            .HasAlternateKey(publication => new { publication.PageId, publication.Id });

        builder.Entity<PagePublication>()
            .HasOne(publication => publication.Page)
            .WithMany(page => page.Publications)
            .HasForeignKey(publication => publication.PageId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<PagePublication>()
            .HasOne(publication => publication.DocSnapshot)
            .WithMany()
            .HasForeignKey(publication => new { publication.DocId, publication.DocVersion })
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<PagePublication>()
            .HasOne(publication => publication.Workflow)
            .WithMany()
            .HasForeignKey(publication => new { publication.WorkflowId, publication.WorkflowRevision })
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<PagePublication>()
            .ToTable(table => table.HasCheckConstraint(
                "ck_page_publications_workflow_pair",
                "(workflow_id IS NULL) = (workflow_revision IS NULL)"));

        builder.Entity<RunbookExecution>()
            .HasOne(execution => execution.Page)
            .WithMany()
            .HasForeignKey(execution => execution.PageId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<RunbookExecution>()
            .HasOne(execution => execution.Publication)
            .WithMany()
            .HasForeignKey(execution => new { execution.PageId, execution.PublicationId })
            .HasPrincipalKey(publication => new { publication.PageId, publication.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<PageFts>()
            .HasOne(fts => fts.Page)
            .WithOne()
            .HasForeignKey<PageFts>(fts => fts.PageId)
            .OnDelete(DeleteBehavior.Cascade);
        return builder;
    }
}
