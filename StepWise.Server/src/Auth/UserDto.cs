using Microsoft.AspNetCore.Mvc;

namespace StepWise.Dto;


public record ListUserRequestDto {
    [FromRoute]public int OrgId { get; init; }
    [FromQuery]public string? Query { get; init; }
}
