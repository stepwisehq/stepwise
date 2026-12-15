using System.ComponentModel.DataAnnotations;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using StepWise.Data.Models;
using StepWise.Orchestration.Dto;
using FluentResult = FluentValidation.Results.ValidationResult;

namespace StepWise.Dto;

public record AuthInfoDto {
    [Required]public bool IsSetupRequired { get; set; }
    [Required]public bool IsRegistrationAllowed { get; set; }
    [Required]public List<AuthMethodDto> Methods { get; set; } = [];
    [Required]public List<DevelopmentUserDto> DevelopmentUsers { get; set; } = [];
}

public record AuthMethodDto {
    [Required]public required string Provider { get; set; }
    public string? Entry { get; set; }
}

public record UserDto {
    [Required]public int?
    OrgId { get; init; }
    [Required]public required Guid
    Id { get; init; }
    [Required]public required string
    UserName { get; init; }
    [Required]public string?
    AvatarUrl { get; init; }

    public static UserDto FromEntity(ApplicationUser user) {
        return new UserDto() {
            OrgId = user.OrgId,
            Id = user.Id,
            UserName = user.UserName!,
            AvatarUrl = user.AvatarUrl,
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

public record DevelopmentLoginDto {
    [Required]public required Guid UserId { get; init; }
}

public record DevelopmentUserDto {
    [Required]public required Guid Id { get; init; }
    [Required]public required string DisplayName { get; init; }
    [Required]public required string UserName { get; init; }
    [Required]public required bool IsSysAdmin { get; init; }
}

public record AuthRegisterDto {
    [Required]public required string
    Email { get; init; }

    [Required]public required string
    Password { get; init; }
}

public record AuthSetupDto : AuthRegisterDto {
    [Required]public required string ConfirmPassword { get; init; }
}

public class AuthSetupDtoValidator : AbstractValidator<AuthSetupDto> {
    public AuthSetupDtoValidator() {
        Include(new AuthRegisterDtoValidator());
        RuleFor(x => x.ConfirmPassword).Equal(x => x.Password).WithMessage("Passwords do not match.");
    }
}

public class AuthRegisterDtoValidator : AbstractValidator<AuthRegisterDto> {
    public AuthRegisterDtoValidator() {
        RuleFor(x => x.Email)
            .NotEmpty()
            .Must(email => email is not null && email.All(char.IsAscii))
            .WithMessage("Email must contain all ASCII characters.")
            .EmailAddress()
            .WithMessage("Email is not valid.");
        RuleFor(x => x.Password).MinimumLength(8);
    }
}

public static partial class ApplicationUserExtensions {
    public static AuthorDto ToAuthorDto(this ApplicationUser user) {
        return new() {
            OrgId = user.OrgId,
            Id = user.Id,
            UserName = user.UserName!
        };
    }
}
