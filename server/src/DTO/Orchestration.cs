using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

using StepWise.Server.Orchestration;

namespace StepWise.Dto;

public record WorkflowCreateDto {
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