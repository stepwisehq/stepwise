using System.ComponentModel.DataAnnotations;
using FluentValidation;
using ValResult = FluentValidation.Results.ValidationResult;


namespace StepWise.Secrets;


public record CreateSecretDto {
    [Required]public required string Name { get; init; }
    [Required]public required string Value { get; init; }
}

public static class CreateSecretDtoExtensions {
    public static ValResult Validate(this CreateSecretDto dto) => new CreateSecretDtoValidator().Validate(dto);
}

public class CreateSecretDtoValidator : AbstractValidator<CreateSecretDto> {
    public CreateSecretDtoValidator() {
        RuleFor(s => s.Name)
            .Matches("^[a-zA-Z0-9_]+$")
                .WithMessage("Acceptable characters include [a-z] [A-Z] [0-9] and [_]")
            .MaximumLength(64);
        RuleFor(s => s.Value)
            .MaximumLength(Constants.MaxValueBytes);
    }
}