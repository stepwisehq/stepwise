using System.ComponentModel.DataAnnotations;
using StepWise.Data.Models;


namespace StepWise.Dto;

public record WorkspaceDto {
    [Required]public required int
    Id { get; init; }
    [Required]public required string
    Name { get; init; }
    [Required]public required int
    OrgId { get; init; }

    [Required]public required bool
    IsDefault { get; init; }

    public static WorkspaceDto FromEntity(Workspace workspace) {
        return new WorkspaceDto {
            Id = workspace.Id,
            Name = workspace.Name,
            OrgId = workspace.OrgId,
            IsDefault = workspace.IsDefault,
        };
    }
}

public record WorkspaceCreateDto {
    [Required]public required string
    Name { get; init; }
}
