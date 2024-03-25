using System.ComponentModel.DataAnnotations;
using System.Text;

namespace StepWise.KeyValueStorage;

public record SecretDto {
    [Required]public required string Name { get; init; }
    public string? Value { get; init; }
    public Guid KeyId { get; init; }
}

public static partial class SecretMapper {
    public static SecretDto ToSecretDto(this KeyValue variable) {
        return new() {
            Name = variable.Name,
            Value = variable.ValueBase64(),
            KeyId = variable.KeyId!.Value
        };
    }
}