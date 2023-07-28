using System.ComponentModel.DataAnnotations;
using System.Runtime.Serialization;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore.Metadata.Internal;

using ProtoBuf;
using ProtoBuf.Grpc;

using StepWise.Server.Orchestration;

namespace StepWise.Dto;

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
    [Required] public required Guid
    Id { get; init; }
    [Required] public required int
    OrgId { get; init; }
    [Required] public int
    Revision { get; init; }
    [Required] public required string
    Name { get; init; }
    [Required] public required string
    Definition { get; init; }

    public static WorkflowDto FromEntity(Workflow entity) {
        return new WorkflowDto {
            Id = entity.Id,
            OrgId = entity.OrgId,
            Revision = entity.Revision,
            Name = entity.Name,
            Definition = entity.Definition.ToJson()
        };
    }
}

public record ExecutionCreateDto {
    [Required]public required int
    WorkflowId { get; init; }
    public int?
    Revision { get; init; }
}

public record ResponseCreateDto {
    [Required]public required string
    State { get; init; }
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
public record ExecutionDto {
    [Required] public Guid
    Id { get; init; }
    [Required] public int
    OrgId { get; init; }
    [Required] public ExecutionStatus
    Status { get; init; } = ExecutionStatus.Running;
    [Required] public required WorkflowRef
    Workflow { get; init; }
    public required string
    CurrentStep { get; init; }
    [Required] public Dictionary<string, ExecutionStateDto>
    States { get; init; } = new();
    [Required] public List<BreakPoint>
    BreakPoints { get; init; } = new();

    public DateTime?
    StartedAt { get; init; }
    public DateTime?
    FinishedAt { get; init; }

    public static ExecutionDto FromEntity(Execution execution) {
        var dto = new ExecutionDto {
            Id = execution.Id,
            OrgId = execution.OrgId,
            Status = execution.Status,
            Workflow = new WorkflowRef { Id = execution.Workflow.Id, Revision = execution.Workflow.Revision },
            CurrentStep = execution.CurrentStep!.Name,
            StartedAt = execution.StartedAt,
            FinishedAt = execution.FinishedAt
        };

        execution.ExecutionSteps.ForEach(e => {
            dto.States[e.Name] = ExecutionStateDto.FromEntity(e);
        });

        return dto;
    }
}

public record ExecutionStateDto {
    [Required] public Guid
    Id { get; init; }
    [Required] public required string
    Name { get; init; }
    [Required] public int
    OrgId { get; init; }
    [Required] public ExecutionStepStatus
    Status { get; init; } = ExecutionStepStatus.Pending;
    [Required] public Dictionary<String, ExecutionPromptDto>
    Prompts { get; init; } = new();

    public DateTime?
    StartedAt { get; init; }
    public DateTime?
    FinishedAt { get; init; }

    public static ExecutionStateDto FromEntity(ExecutionStep state) {
        var dto = new ExecutionStateDto {
            Id = state.Id,
            Name = state.Name,
            OrgId = state.OrgId,
            Status = state.Status,
            StartedAt = state.StartedAt,
            FinishedAt = state.FinishedAt
        };

        state.Prompts.ForEach(p => {
            dto.Prompts[p.Name] = ExecutionPromptDto.FromEntity(p);
        });

        return dto;
    }
}

public record ExecutionPromptDto {
    public ushort
    Id { get; init; }
    public PromptType
    Type { get; init; }
    public required string
    Name { get; init; }
    public bool
    IsSatisfied { get; init; }
    public object?
    Value { get; init; }

    public static ExecutionPromptDto FromEntity(ExecutionPrompt entity) {
        var dto = new ExecutionPromptDto {
            Id = entity.Id,
            Name = entity.Name,
            Type = entity.Type,
            IsSatisfied = entity.IsSatisfied,
            Value = entity.GetValue()
        };

        return dto;
    }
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