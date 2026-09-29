using Aspire.Hosting.ApplicationModel;

namespace StepWise.AppHost;

public static class TeiEmbeddingResource
{
    public const string ConnectionName = "feature-embeddings";
    public const string ModelId = "nomic-ai/nomic-embed-text-v1.5";
    public const string ModelRevision = "e9b6763023c676ca8431644204f50c2b100d9aab";
    public const string Image = "ghcr.io/huggingface/text-embeddings-inference@sha256:2538ea1c9640d3763b15af668039d24172d063b42337b0c27796fc2be180c78d";
    public const int MaxClientBatchSize = 32;
    public const int MaxBatchTokens = 8_192;

    public static IResourceBuilder<ContainerResource> AddTeiEmbedding(
        this IDistributedApplicationBuilder builder,
        string name,
        string cacheVolumeName) =>
        builder.AddContainer(name, Image)
            .WithArgs(
                "--model-id", ModelId,
                "--revision", ModelRevision,
                "--port", "80",
                "--max-client-batch-size", MaxClientBatchSize.ToString(),
                "--max-batch-tokens", MaxBatchTokens.ToString())
            .WithEnvironment("AUTO_TRUNCATE", "false")
            .WithHttpEndpoint(targetPort: 80, name: "http")
            .WithHttpHealthCheck("/health")
            .WithVolume(cacheVolumeName, "/data");

    public static ReferenceExpression GetConnectionString(
        this IResourceBuilder<ContainerResource> resource) =>
        ReferenceExpression.Create($"Endpoint={resource.GetEndpoint("http")}/v1;Model={ModelId}");
}
