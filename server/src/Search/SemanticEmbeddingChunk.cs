using Pgvector;

namespace StepWise.Search;

public class SemanticEmbeddingChunk
{
    public required Guid EmbeddingId { get; init; }
    public SemanticEmbedding? Embedding { get; init; }
    public required int Ordinal { get; init; }
    public required string Text { get; init; }
    public required int FromPosition { get; init; }
    public required int ToPosition { get; init; }
    public required Vector Vector { get; init; }
}
