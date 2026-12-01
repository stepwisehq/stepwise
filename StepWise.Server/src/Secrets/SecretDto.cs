using System.ComponentModel.DataAnnotations;
using FluentValidation;
using Riok.Mapperly.Abstractions;

namespace StepWise.Secrets;

public record SecretDto {
    [Required]public required string Name { get; init; }
    public string? Value { get; init; }
}

[Mapper]
public static partial class SecretMapper {
    public static partial SecretDto ToDto(this Secret secret);
}