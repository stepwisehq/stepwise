
using System.ComponentModel.DataAnnotations;


namespace StepWise.Dto;

public record FileInfoDto {
    [Required]public required Guid
    Id { get; init; }
    [Required]public required string
    MediaType { get; init; }
    public string?
    FileName { get; set; }
    [Required]public required string
    Url { get; init;}
}
