using System.Runtime.InteropServices;
using Aspire.Hosting.ApplicationModel;
using Microsoft.Extensions.Configuration;

namespace StepWise.AppHost;

public static class TeiEmbeddingResource
{
    public const string ConnectionName = "feature-embeddings";
    public const string ModelId = "nomic-ai/nomic-embed-text-v1.5";
    public const string Image = "ghcr.io/huggingface/text-embeddings-inference";
    public const int MaxClientBatchSize = 32;
    public const int MaxBatchTokens = 8_192;

    public static IResourceBuilder<ContainerResource> AddTeiEmbedding(
        this IDistributedApplicationBuilder builder,
        string name,
        string cacheVolumeName)
    {
        var version = builder.Configuration.GetRequiredValue("Tei:Version");
        var modelRevision = builder.Configuration.GetRequiredValue("Tei:ModelRevision");
        // TEI tags its CPU build per architecture instead of publishing a multi-arch image.
        var tag = RuntimeInformation.OSArchitecture == Architecture.Arm64 ? $"cpu-arm64-{version}" : $"cpu-{version}";

        return builder.AddContainer(name, Image, tag)
            .WithArgs(
                "--model-id", ModelId,
                "--revision", modelRevision,
                "--port", "80",
                "--max-client-batch-size", MaxClientBatchSize.ToString(),
                "--max-batch-tokens", MaxBatchTokens.ToString())
            .WithEnvironment("AUTO_TRUNCATE", "false")
            .WithHttpEndpoint(targetPort: 80, name: "http")
            .WithHttpHealthCheck("/health")
            .WithVolume(cacheVolumeName, "/data");
    }

    public static ReferenceExpression GetConnectionString(
        this IResourceBuilder<ContainerResource> resource) =>
        ReferenceExpression.Create($"Endpoint={resource.GetEndpoint("http")}/v1;Model={ModelId}");

    private static string GetRequiredValue(this IConfiguration configuration, string key) =>
        configuration[key] ?? throw new InvalidOperationException($"AppHost configuration '{key}' is required.");
}
