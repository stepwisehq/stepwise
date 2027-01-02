using System.ComponentModel.DataAnnotations;

namespace StepWise.Dto;

public record ConnectedAppDto {
    [Required]public required Guid Id { get; init; }
    [Required]public required string AppName { get; init; }
    [Required]public required string OrgName { get; init; }
}

public record ConnectedAppsDto {
    [Required]public required List<ConnectedAppDto> Apps { get; init; }
    [Required]public required string RequestToken { get; init; }
}

public record ConnectedAppConsentDto {
    [Required]public required string ClientId { get; init; }
    [Required]public required string RequestUri { get; init; }
    [Required]public required string Interaction { get; init; }
    [Required]public required string FormFieldName { get; init; }
    [Required]public required string RequestToken { get; init; }
    [Required]public required string Account { get; init; }
    [Required]public required string OrgName { get; init; }
    [Required]public required string AppName { get; init; }
    [Required]public required string Resource { get; init; }
    [Required]public required double AccessTokenLifetimeSeconds { get; init; }
    public double? RefreshTokenLifetimeSeconds { get; init; }
}
