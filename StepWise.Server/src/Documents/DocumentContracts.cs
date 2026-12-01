using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace StepWise.Documents;

public record DocMaterial
{
    public required string Schema { get; init; }
    public required int Version { get; init; }
    public required JsonElement BaseDoc { get; init; }
    public required List<ICommit> Commits { get; init; }
}

public interface ICommit
{
    [Required] int Version { get; init; }
    [Required] string Ref { get; init; }
    [Required] JsonElement Steps { get; init; }
}
