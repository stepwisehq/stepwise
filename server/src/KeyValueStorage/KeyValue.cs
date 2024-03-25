using System.Text;
using StepWise.Data.Models;


namespace StepWise.KeyValueStorage;

public class KeyValue {
    public required KeyValueType Type { get; init; }
    public Guid Id { get; init; } = Guid.NewGuid();
    public Organization? Org { get; init; }
    public required int OrgId { get; init; }
    public int? WorkspaceId { get; init; }
    public required string Name { get; init; }
    public byte[]? Value { get; init; }
    public Guid? KeyId { get; init; }


    public string? ValueBase64() =>
        Value is null ? null : Convert.ToBase64String(Value);

    public string? ValueString() =>
        Value is null ? null : Encoding.UTF8.GetString(Value);
}