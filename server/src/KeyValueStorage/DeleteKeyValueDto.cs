using System.ComponentModel.DataAnnotations;


namespace StepWise.KeyValueStorage;

public record DeleteKeyValueDto {
    [Required]public required KeyValueType Type { get; init; }
    [Required]public required string Name { get; init; }
}