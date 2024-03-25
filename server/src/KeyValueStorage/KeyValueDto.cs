using System.ComponentModel.DataAnnotations;
using System.Text;

namespace StepWise.KeyValueStorage;

public record KeyValueDto {
    [Required]public required KeyValueType Type { get; init; }
    [Required]public required string Name { get; init; }
    public string? Value { get; init; }
    public Guid? KeyId { get; init; }
}

public static partial class SecretMapper {
    public static KeyValueDto ToDto(this KeyValue kv) {
        var value = kv.Value;

        return new() {
            Type = kv.Type,
            Name = kv.Name,
            Value = value is not null ? Encoding.Default.GetString(value) : null,
            KeyId = kv.KeyId
        };
    }
}