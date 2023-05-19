using System.ComponentModel.DataAnnotations;


namespace StepWise.Dto;

public record RunbookCreateDto {
    [Required]public required string
    Name { get; init; }
}

public record RunbookUpdateDto {
    public string?
    Name { get; init; }
}

public record RunbookDto {
    [Required]public required int
    Id { get; init; }
    [Required]public required string
    Name { get; init; }
    [Required]public required int
    OrgId { get; init; }
    [Required]public required int
    WorkspaceId { get; init; }
    [Required]public required int
    DocId { get; init; }
    [Required]public required WorkflowRef
    Workflow { get; init; }
}