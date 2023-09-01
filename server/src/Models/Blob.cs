using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using StepWise.Data.Models.Intefaces;

namespace StepWise.Data.Models;

[Index(nameof(OrgId), nameof(ContainerName), nameof(Name), IsUnique = true)]
public class Blob {
    public required Guid
    Id { get; init; }

    public Organization?
    Org { get; init; }
    public required int OrgId { get; set; }

    public required string
    ContainerName { get; set; } = "default";

    public required string
    Name { get; set; }

    public required string
    MediaType { get; set; }

    public byte[]?
    Content { get; init; }

    public required long
    Size { get; init; }

    public DateTime
    CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime?
    UpdatedAt { get; set; }
}

public class LargeObjectBlob {
    [ForeignKey(nameof(Blob))]
    public required Guid
    Id { get; init; }
    public Blob? Blob { get; init; }

    [Column(TypeName="oid")]
    required public uint
    Loid { get; init; }
}

public class Attachment : ITemporal {
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public required Guid
    Id { get; init; } = Guid.NewGuid();

    public required int OrgId { get; set; }
    public Organization?
    Org { get; init; }

    public required Guid UserId { get; init; }
    public ApplicationUser?
    User { get; init; }

    public required Guid FileId { get; init; }
    public required Blob
    File { get; init; }

    public DateTime
    CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime?
    UpdatedAt { get; set; }
}