using System.Data.Common;
using System.ClientModel;
using System.ClientModel.Primitives;
using Microsoft.EntityFrameworkCore;
using OpenAI;
using OpenAI.Embeddings;
using StepWise.Data.Models;
using StepWise.Services.FullTextSearch;

namespace StepWise.Search;

public static class SearchFeature {
    public static IServiceCollection AddStepWiseSearch(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddScoped<RunbookSearchService>();
        var section = configuration.GetSection(SearchOptions.SectionName);
        services.Configure<SearchOptions>(section);
        var searchOptions = section.Get<SearchOptions>() ?? new();
        if (!searchOptions.SemanticEnabled) return services;

        var connectionString = configuration.GetConnectionString(NomicEmbeddingProfile.ConnectionName)
            ?? throw new InvalidOperationException(
                $"Connection string '{NomicEmbeddingProfile.ConnectionName}' is required.");
        DbConnectionStringBuilder connection;
        try
        {
            connection = new() { ConnectionString = connectionString };
        }
        catch (ArgumentException exception)
        {
            throw new InvalidOperationException("The embedding connection string is invalid.", exception);
        }
        var endpoint = (connection.TryGetValue("Endpoint", out var endpointValue) ? endpointValue as string : null)
            ?? throw new InvalidOperationException("The embedding connection string must contain an Endpoint.");
        var model = (connection.TryGetValue("Model", out var modelValue) ? modelValue as string : null)
            ?? throw new InvalidOperationException("The embedding connection string must contain a Model.");
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var endpointUri) ||
            endpointUri.Scheme is not ("http" or "https") || string.IsNullOrWhiteSpace(endpointUri.Host))
        {
            throw new InvalidOperationException("The embedding Endpoint must be an absolute HTTP or HTTPS URL.");
        }
        if (model != NomicEmbeddingProfile.ModelId)
        {
            throw new InvalidOperationException($"The embedding Model must be '{NomicEmbeddingProfile.ModelId}'.");
        }
        var apiKey = connection.TryGetValue("ApiKey", out var apiKeyValue)
            ? apiKeyValue as string ?? "local-tei"
            : "local-tei";

        services.AddSingleton(NomicEmbeddingProfile.Create());
        services.AddSingleton<SemanticChunker>();
        services.AddHttpClient(OpenAiEmbeddingClient.HttpClientName)
            .AddAsKeyed(ServiceLifetime.Transient);
        services.AddTransient<EmbeddingClient>(serviceProvider =>
        {
            var httpClient = serviceProvider
                .GetRequiredKeyedService<HttpClient>(OpenAiEmbeddingClient.HttpClientName);
            var options = new OpenAIClientOptions
            {
                Endpoint = endpointUri,
                RetryPolicy = new ClientRetryPolicy(0),
                Transport = new HttpClientPipelineTransport(httpClient),
            };

            return new EmbeddingClient(model, new ApiKeyCredential(apiKey), options);
        });
        services.AddTransient<OpenAiEmbeddingClient>();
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
