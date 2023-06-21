using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;


namespace StepWise.Dto;

public record CommitDto {
    [Required]public required Guid
    DocId { get; init; }

    [Required]public int
    Version { get; init; }

    [Required]public required string
    Ref { get; init; }

    [Required]public required JsonElement
    Steps { get; init; }
}

public record DocSnapshotDto {
    [Required]public required int
    DocId { get; init; }

    [Required]public int
    Version { get; init; }

    [Required]public required JsonElement
    Doc { get; init; }
}