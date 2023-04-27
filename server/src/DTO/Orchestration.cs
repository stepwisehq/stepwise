using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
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

public record ExecutionDto {
    public long
    Id { get; init; }
    public int
    OrgId { get; init; }
    public ExecutionStatus
    Status { get; init; } = ExecutionStatus.Running;
    public required WorkflowRef
    Workflow { get; init; }
    public required string
    CurrentState { get; init; }
    public Dictionary<string, ExecutionStateDto>
    States { get; init; } = new();
    public List<BreakPoint>
    BreakPoints { get; init; } = new();

    public static ExecutionDto FromEntity(Execution execution) {
        var dto = new ExecutionDto {
            Id = execution.Id,
            OrgId = execution.OrgId,
            Status = execution.Status,
            Workflow = new WorkflowRef { Id = execution.Workflow.Id, Revision = execution.Workflow.Revision },
            CurrentState = execution.CurrentState
        };
        
        execution.ExecutionStates.ForEach(e => {
            dto.States[e.Name] = ExecutionStateDto.FromEntity(e);
        });

        return dto;
    }
}

public record ExecutionStateDto {
    public short
    Id { get; init; }
    public required string
    Name { get; init; }
    public int
    OrgId { get; init; }
    public ExecutionStateStatus
    Status { get; init; } = ExecutionStateStatus.Pending;
    public Dictionary<String, ExecutionPromptDto>
    Prompts { get; init; } = new();

    public static ExecutionStateDto FromEntity(ExecutionState state) {
        var dto = new ExecutionStateDto {
            Id = state.Id,
            Name = state.Name,
            OrgId = state.OrgId,
            Status = state.Status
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