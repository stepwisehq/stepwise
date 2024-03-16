using System.ComponentModel.DataAnnotations;
using FluentValidation;


namespace StepWise.Secrets;

public record CreateSecretDto {
    [Required]public required string Name { get; init; }
    [Required]public required string Value { get; init; }
}

public class CreateSecretDtoValidator : AbstractValidator<CreateSecretDto> {
    public CreateSecretDtoValidator() {
        RuleFor(s => s.Name)
            .Matches("^[a-zA-Z0-9_]+$")
            .MaximumLength(64);
        RuleFor(s => s.Value)
            .MaximumLength(4096);
    }
}