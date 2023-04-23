using System.ComponentModel.DataAnnotations;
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