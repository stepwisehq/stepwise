using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;


namespace StepWise.Data.Models;

[Index(nameof(OrgId), nameof(Name), IsUnique = true)]
[Index(nameof(OrgId), nameof(Key), IsUnique = true)]
public class Workspace {
    public int
    Id { get; init; }

    [Column(TypeName = "citext")]
    public required string
    Name { get; set; }

    [Column(TypeName = "citext")]
    public required string
    Key { get; set; }

    public Organization?
    Org { get; init; }
    public int OrgId { get; set; }

    public bool
    IsDefault { get; set; } = false;

    public required ItemContainer
    PageContainer { get; set; }
    public Guid PageContainerId { get; set; }

    public void AddPage(Page page) {
        page.Workspace = this;
        if (page.Doc is not null) page.Doc.Workspace = this;
        page.ItemContainer = PageContainer;
    }

    public DateTime
    CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime?
    UpdatedAt { get; set; }
}
