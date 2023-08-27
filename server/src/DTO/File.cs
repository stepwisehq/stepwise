using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace StepWise.Dto;

public record FileCreateDto {
    [Required][FromRoute]public required int
    Org { get; init; }
    [Required][FromHeader(Name="Content-Length")]public required long
    Length { get; init; }
    [Required][FromHeader(Name="Content-Type")]public required string
    MediaType { get; init; }
    [Required][FromHeader(Name="x-sw-filename")]public required string
    FileName { get; init; }
}

public record FileInfoDto {
    [Required]public required Guid
    Id { get; init; }
    [Required]public required string
    MediaType { get; init; }
    public string?
    FileName { get; set; }
    [Required]public required long
    Length { get; init; }
    [Required]public required string
    Url { get; init;}
}

public record AttachmentDto {
    [Required]public required Guid
    Id { get; init; } = Guid.NewGuid();
    [Required]public required int
    OrgId { get; set; }
    [Required]public required
    Guid authorId { get; init; }
    [Required]public required FileInfoDto
    File { get; init; }

    [Required]public DateTime
    CreatedAt { get; set; } = DateTime.UtcNow;
    [Required]public DateTime
    UpdatedAt { get; set; }
}