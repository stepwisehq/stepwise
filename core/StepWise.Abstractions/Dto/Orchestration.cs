using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;
using ProtoBuf;

namespace StepWise.Orchestration.Dto;

public record WorkflowCreateDto {
    [Required] public required string?
    Name { get; init; }
    [Required] public required string
    Definition { get; init; }
}

public record WorkflowUpdateDto {
    [Required] public required Guid
    Id { get; init; }
    [Required] public required string?
    Name { get; init; }
    [Required] public required string
    Definition { get; init; }
}

public record WorkflowDto {
    [Required]public required WorkflowRef
    Ref { get; init; }
    [Required] public required int
    OrgId { get; init; }
    [Required] public required string
    Name { get; init; }
    [Required] public required string
    Definition { get; init; }
}

public record ExecutionCreateDto {
    [Required]public required int
    WorkflowId { get; init; }
    public int?
    Revision { get; init; }
}

public record ResponseCreateDto {
    [Required]public required string
    Step { get; init; }
    [Required]public required string
    Prompt { get; init; }
    [Required]public JsonElement
    Value { get; init; }

    public object? GetValue() {
        return Value.ValueKind switch {
            JsonValueKind.Null => null,
            JsonValueKind.False => false,
            JsonValueKind.True => true,
            JsonValueKind.Number => Value.GetDouble(),
            JsonValueKind.String => Value.GetString(),
            _ => throw new InvalidCastException()
        };
    }
}

public record WorkflowRef {
    [Required] public Guid
    Id { get; init; }
    [Required] public int
    Revision { get; init; }
}


[ProtoContract(ImplicitFields = ImplicitFields.AllPublic)]
public record AuthorDto {
    [Required] public required int OrgId { get; init; }
    [Required] public Guid Id { get; init; }
    [Required] public required string Login { get; init; }
}

[ProtoContract(ImplicitFields = ImplicitFields.AllPublic)]
public record ExecutionDto {
    [Required] public int
    OrgId { get; init; }
    [Required] public Guid
    Id { get; init; }
    [Required] public ExecutionStatus
    Status { get; init; } = ExecutionStatus.Running;
    [Required] public required AuthorDto
    Author { get; init; }
    [Required] public required WorkflowRef
    Workflow { get; init; }
    public string?
    CurrentStep { get; init; }
    [Required] public Dictionary<string, ExecutionStepDto>
    Steps { get; init; } = new();
    [Required] public List<IBreakPoint>
    BreakPoints { get; init; } = new();

    [Required] public required DateTime
    CreatedAt { get; init; }
    public DateTime?
    StartedAt { get; init; }
    public DateTime?
    FinishedAt { get; init; }
}

public record ExecutionStepDto {
    [Required] public Guid
    Id { get; init; }
    [Required] public required string
    Key { get; init; }
    public string?
    Name { get; init; }
    [Required] public int
    OrgId { get; init; }
    [Required] public StepStatus
    Status { get; init; } = StepStatus.Pending;
    [Required] public Dictionary<String, ExecutionPromptDto>
    Prompts { get; init; } = new();

    public DateTime?
    StartedAt { get; init; }
    public DateTime?
    FinishedAt { get; init; }
}

public record ExecutionPromptDto {
    [Required] public Guid
    Id { get; init; }
    [Required] public PromptType
    Type { get; init; }
    [Required] public required string
    Key { get; init; }
    public string?
    Name { get; init; }
    [Required] public bool
    IsSatisfied { get; init; }
    public object?
    Value { get; init; }

    [Required] public List<ResponseRecordDto>
    Responses { get; init; } = [];
}

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type", UnknownDerivedTypeHandling = JsonUnknownDerivedTypeHandling.FailSerialization)]
[JsonDerivedType(typeof(AckResponseRecordDto), typeDiscriminator: nameof(PromptType.Ack))]
[JsonDerivedType(typeof(ApprovalResponseRecordDto), typeDiscriminator: nameof(PromptType.Approval))]
public abstract record ResponseRecordDto {
    [Required, JsonIgnore] public abstract PromptType Type { get; }
    [Required] public required AuthorDto
    Author { get; init; }

    protected object? _value;
    [Required] public virtual object? Value { get => _value; init => _value = value; }

    [Required] public required DateTime
    CreatedAt { get; init; }
}

public record AckResponseRecordDto : ResponseRecordDto
{
    public override PromptType Type { get; } = PromptType.Ack;
    public new bool? Value { get => (bool?)_value; init => _value = value; }
}

public record ApprovalResponseRecordDto : ResponseRecordDto {
    public override PromptType Type { get; } = PromptType.Approval;
    public new bool? Value { get => (bool?)_value; init => _value = value; }
}

[ProtoContract(ImplicitFields = ImplicitFields.AllPublic)]
public record ListExecutionReq {
    public int OrgId { get; init; }
}

[ProtoContract(ImplicitFields = ImplicitFields.AllPublic)]
public record SendTaskSuccessReq {
    public Guid TaskId { get; init; }
}

[ProtoContract(ImplicitFields = ImplicitFields.AllPublic)]
public record SendTaskFailureReq {
    public Guid TaskId { get; init; }
    public string? Error { get; init; }
}


public record BulkResponseCreateDto
{
    [Required]public required string
    Step { get; init; }
    public List<ResponseDto>
    Prompts { get; init; } = new();
}


[JsonPolymorphic(TypeDiscriminatorPropertyName = "type", UnknownDerivedTypeHandling = JsonUnknownDerivedTypeHandling.FailSerialization)]
[JsonDerivedType(typeof(AckResponseDto), typeDiscriminator: nameof(PromptType.Ack))]
[JsonDerivedType(typeof(ApprovalResponseDto), typeDiscriminator: nameof(PromptType.Approval))]
public abstract record ResponseDto {
    [Required]public abstract PromptType Type { get; }
    [Required]public required string Key { get; init; }
    protected object? _value;
    public virtual object? Value { get => _value; init => _value = value; }
}

public record AckResponseDto : ResponseDto
{
    [JsonIgnore]public override PromptType Type { get; } = PromptType.Ack;
    public new bool? Value { get => (bool?)_value; init => _value = value; }
}

public record ApprovalResponseDto : ResponseDto {
    [JsonIgnore]public override PromptType Type { get; } = PromptType.Approval;
    public new bool? Value { get => (bool?)_value; init => _value = value; }
}