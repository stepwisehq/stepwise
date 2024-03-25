using System.ComponentModel.DataAnnotations;
using FluentValidation;
using ValResult = FluentValidation.Results.ValidationResult;


namespace StepWise.KeyValueStorage;


public record CreateKeyValueDto {
    [Required]public required KeyValueType Type { get; init; }
    [Required]public required string Name { get; init; }
    [Required]public required string Value { get; init; }
}

public static class CreateVariableDtoExtensions {
    public static ValResult Validate(this CreateKeyValueDto dto) => new CreateVariableDtoValidator().Validate(dto);
}

public class CreateVariableDtoValidator : AbstractValidator<CreateKeyValueDto> {
    public CreateVariableDtoValidator() {
        RuleFor(s => s.Name)
            .Matches("^[a-zA-Z0-9_]+$")
                .WithMessage("Acceptable characters include [a-z] [A-Z] [0-9] and [_]")
            .MaximumLength(64);
        RuleFor(s => s.Value)
            .MaximumLength(Constants.MaxValueBytes);
    }
}