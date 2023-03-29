using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace StepWise.Data.Models;

public class Blob {
    public required Guid
    Id { get; init; }

    public Org?
    Org { get; init; }
    public required int OrgId { get; set; }

    public required string
    MediaType { get; set; }

    public string?
    FileName { get; set; }

    public byte[]?
    Content { get; init; }

    public required int
    Length { get; init; }
}

public class LargeObjectBlob {
    public required Guid
    Id { get; init; }

    [Column(TypeName="oid")]
    required public uint
    Oid { get; init; }
}