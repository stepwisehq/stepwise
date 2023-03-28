
using System.ComponentModel.DataAnnotations;


namespace StepWise.Dto;

public record FileInfoDto {
    [Required]public required Guid Id { get; init; }
}