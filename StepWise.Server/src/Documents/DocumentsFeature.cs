using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using StepWise.Authorization;
using StepWise.Data.Models;
using StepWise.Services;
using StepWise.Hubs;
using StepWise.Signaling;

namespace StepWise.Documents;

public static class DocumentsFeature {
    public static IServiceCollection AddStepWiseDocuments(this IServiceCollection services) {
        services.AddScoped<DocService>();
        services.AddSingleton<DocumentPresence>();
        services.AddSignal<DocumentCommitted>("documents.committed.v1");
        services.AddHostedService<DocumentSignalRelay>();
        services.AddSingleton<IAuthorizationHandler, DocListHandler>();
        services.AddSingleton<IAuthorizationHandler, DocCreateHandler>();
        services.AddSingleton<IAuthorizationHandler, DocAuthorizationHandler>();
        services.AddSingleton<DocumentSchemas>();
        return services;
    }

    public static ModelBuilder ConfigureDocuments(this ModelBuilder builder) {
        builder.Entity<DocSnapshot>()
            .HasOne(s => s.Doc)
            .WithMany(d => d.Snapshots)
            .HasForeignKey(s => s.DocId);
        return builder;
    }

    public static IEndpointRouteBuilder MapDocuments(this IEndpointRouteBuilder endpoints) {
        endpoints.MapHub<DocHub>("/hub/doc");
        return endpoints;
    }
}
