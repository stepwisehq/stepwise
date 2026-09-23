using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using StepWise.Data.Models;
using StepWise.Services.FullTextSearch;

namespace StepWise.Search;

public static class SearchFeature {
    public static IServiceCollection AddStepWiseSearch(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(SemanticEmbeddingProvider.NomicConnectionName)
            ?? throw new InvalidOperationException(
                $"Connection string '{SemanticEmbeddingProvider.NomicConnectionName}' is required.");
        var connection = new DbConnectionStringBuilder { ConnectionString = connectionString };
        var endpoint = connection["Endpoint"] as string
            ?? throw new InvalidOperationException("The Ollama connection string must contain an Endpoint.");

        services.AddSingleton(SemanticEmbeddingProvider.CreateNomic());
        services.AddSingleton<SemanticChunker>();
        services.AddHttpClient<SemanticEmbeddingClient>(SemanticEmbeddingClient.HttpClientName, client =>
            client.BaseAddress = new Uri(endpoint.EndsWith('/') ? endpoint : endpoint + "/"));
        return services;
    }

    public static ModelBuilder ConfigureSearch(this ModelBuilder builder) {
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

        builder.HasPostgresExtension("vector");

        builder.Entity<SemanticEmbedding>(entity =>
        {
            entity.HasKey(embedding => embedding.Id);
            entity.HasOne(embedding => embedding.Document)
                .WithMany()
                .HasForeignKey(embedding => embedding.DocumentId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(embedding => embedding.DocumentId).IsUnique();
            entity.HasIndex(embedding => new
            {
                embedding.OrgId,
                embedding.WorkspaceId,
            });
        });

        builder.Entity<SemanticEmbeddingChunk>(entity =>
        {
            entity.HasKey(chunk => new { chunk.EmbeddingId, chunk.Ordinal });
            entity.Property(chunk => chunk.Vector).HasColumnType("vector");
            entity.HasOne(chunk => chunk.Embedding)
                .WithMany(embedding => embedding.Chunks)
                .HasForeignKey(chunk => chunk.EmbeddingId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        return builder;
    }

    public static async Task SeedSearchAsync(this StepWiseDbContext db) {
        foreach (var (k, v) in RewriteList.Synonyms) {
            var sub = $"{k}|{v}";
            await db.Database.ExecuteSqlAsync($@"
                INSERT INTO fts_rewrites VALUES
                (to_tsquery('english', {k}), to_tsquery('english', {sub})),
                (to_tsquery('english', {v}), to_tsquery('english', {sub}))
                ON CONFLICT(target) DO UPDATE SET substitute = EXCLUDED.substitute
            ");
        }
    }
}
