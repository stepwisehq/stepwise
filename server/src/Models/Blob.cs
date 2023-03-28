using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace StepWise.Data.Models;

public class Blob {
    public required Guid
    Id { get; init; }

    public byte[]?
    Content { get; init; }

    [Column(TypeName="oid")]
    public uint
    LargeObject { get; init; }
}
