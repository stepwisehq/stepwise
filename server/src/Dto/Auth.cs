using System.ComponentModel.DataAnnotations;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using StepWise.Data.Models;
using FluentResult = FluentValidation.Results.ValidationResult;

namespace StepWise.Dto;

public record UserDto {
    [Required]public required string
    UserName { get; init; }
    [Required]public required int
    OrgId { get; init; }

    public static UserDto FromEntity(ApplicationUser user) {
        return new UserDto() {
            OrgId = user.OrgId,
            UserName = user.UserName!,
        };
    }
}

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

public class AuthRegisterDtoValidator : AbstractValidator<AuthRegisterDto> {
    public AuthRegisterDtoValidator() {
        RuleFor(x => x.Email)
            .Must(email => email.All(char.IsAscii))
            .WithMessage("Email must contain all ASCII characters.")
            .EmailAddress()
            .WithMessage("Email is not valid.");
        RuleFor(x => x.Password).MinimumLength(8);
    }
}