using System.ComponentModel.DataAnnotations;
using System.Text;

namespace StepWise.KeyValueStorage;

public record KeyValueDto {
    [Required]public required string Name { get; init; }
    public string? Value { get; init; }
    public Guid? KeyId { get; init; }
}

public static partial class SecretMapper {
    public static KeyValueDto ToDto(this KeyValue variable) {
        var value = variable.Value;

        return new() {
            Name = variable.Name,
            Value = value is not null ? Encoding.Default.GetString(value) : null
        };
    }
}