using System.ComponentModel.DataAnnotations;

using StepWise.Data.Models;


namespace StepWise.Dto;

public record OrgDto {
    [Required]public required int
    Id { get; init; }
    [Required]public required string
    Name { get; init; }
    [Required]public required string
    Key { get; init; }
    [Required]public required string
    EmailDomain { get; init; }

    public static OrgDto FromEntity(Organization entity) {
        return new OrgDto {
            Id = entity.Id,
            Name = entity.Name,
            Key = entity.Key,
            EmailDomain = entity.EmailDomain
        };
    }
}

public record OrgCreateDto {
    [Required]public required string
    Name { get; init; }
    [Required]public required string
    Key { get; init; }
    [Required]public required string
    EmailDomain { get; init; }
}


public record OrgStatusDto {
    [Required]public int CompletedExecutions { get; init; }
    [Required]public int RunningExecutions { get; init; }
    [Required]public int PendingPromps { get; init; }
}