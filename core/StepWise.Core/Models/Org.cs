using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace StepWise.Data.Models;


public record OrgKey(int? Id);

[Index(nameof(EmailDomain), IsUnique = true)]
[Index(nameof(Key), IsUnique = true)]
[Table("Orgs")]
public class Organization {
    public int
    Id { get; init; }

    public required string
    Name { get; init; }

    [Column(TypeName = "citext")]
    public required string
    Key { get; init; }

    [Column(TypeName = "citext")]
    public required string
    EmailDomain { get; init; }
}