using StepWise.Data.Models;

namespace StepWise.Search;

public class SemanticEmbedding
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required int OrgId { get; set; }
    public required int WorkspaceId { get; set; }
    public required Guid DocumentId { get; init; }
    public Doc? Document { get; init; }
    public required int IndexedSnapshotVersion { get; init; }
    public List<SemanticEmbeddingChunk> Chunks { get; init; } = [];
}
