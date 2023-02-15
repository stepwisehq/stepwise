using System.ComponentModel.DataAnnotations;


namespace StepWise.Dto;

public record AuthLoginDto {
    [Required]public required string
    UserName { get; init; }

    [Required]public required string
    Password { get; init; }

    public bool
    RememberMe { get; init; } = false;
}

public record AuthRegisterDto {
    [Required]public required string
    Email { get; init; }

    [Required]public required string
    Password { get; init; }
}