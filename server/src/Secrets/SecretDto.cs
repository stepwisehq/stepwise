using Riok.Mapperly.Abstractions;

namespace StepWise.Secrets;

public record SecretDto {
    public string Name { get; init; }
    public string Value { get; init; }
}

[Mapper]
public static partial class SecretMapper {
    public static partial SecretDto ToDto(this Secret secret);
}