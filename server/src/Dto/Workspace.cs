using System.ComponentModel.DataAnnotations;


namespace StepWise.Dto;

public record WorkspaceDto {
    [Required]public required int
    Id { get; init; }
    [Required]public required string
    Name { get; init; }
    [Required]public required int
    OrgId { get; init; }
}

public record WorkspaceCreateDto {
    [Required]public required string
    Name { get; init; }
}