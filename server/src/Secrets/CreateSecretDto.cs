using System.ComponentModel.DataAnnotations;

namespace StepWise.Secrets;


public record CreateSecretDto {
    [Required]public required string Name { get; init; }
    [Required]public required string Value { get; init; }
}