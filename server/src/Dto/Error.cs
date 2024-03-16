using System.ComponentModel.DataAnnotations;
using FluentValidation.Results;
using FluentResult = FluentValidation.Results.ValidationResult;

namespace StepWise.Dto;

public record ErrorDto {
    [Required]public required string Message { get; init; }
    [Required]public required string Code { get; init; }
    [Required]public List<ValidationErrorDto> Errors { get; init; } = new();
}

public record ValidationErrorDto {
    [Required]public string Property { get; init; } = "";
    [Required]public required string Message { get; init; }
    [Required]public required string Code { get; init; }

    public static List<ValidationErrorDto> FromFluentResult(FluentResult result) {
        return result.Errors.Select(FromFluentFailure).ToList();
    }

    public static ValidationErrorDto FromFluentFailure(ValidationFailure failure) {
        return new ValidationErrorDto {
            Property = failure.PropertyName,
            Message = failure.ErrorMessage,
            Code = failure.ErrorCode
        };
    }
}

public static class FluentExtensions {
    public static List<ValidationErrorDto> ToDto(this FluentResult result) {
        return result.Errors.Select(e => e.ToDto()).ToList();
    }

    public static ValidationErrorDto ToDto(this ValidationFailure failure) {
        return new ValidationErrorDto {
            Property = failure.PropertyName,
            Message = failure.ErrorMessage,
            Code = failure.ErrorCode
        };
    }
}