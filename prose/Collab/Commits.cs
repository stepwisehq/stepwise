using StepWise.Prose.Model;
using StepWise.Prose.Transform;


namespace StepWise.Prose.Collab;

// Contains the data necessaryto construct a document up to the given version.
public record DocMaterial {
    public required string
    Schema { get; init; }
    public required int
    Version { get; init; }
    public required Node
    BaseDoc { get; init; }
    public required List<ICommit>
    Commits { get; init; }
}

public interface ICommit
{
    int Version { get; init; }
    string Ref { get; init; }
    List<Step> Steps { get; init; }
}

public record Commit : ICommit
{
    public required int
    Version { get; init; }
    public required string
    Ref { get; init; }
    public required List<Step>
    Steps { get; init; }
}