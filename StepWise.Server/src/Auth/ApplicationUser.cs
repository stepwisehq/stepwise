using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace StepWise.Data.Models;

public class ApplicationUser : IdentityUser<Guid> {
    public Organization?
    Org { get; init; }
    public List<Organization>
    Orgs { get; init; } = [];
    public required int?
    OrgId { get; set; }
    public List<UserOrgMembership>
    OrgMemberships { get; init; } = [];
    public bool
    IsSysAdmin { get; init; }
    public bool IsAccountApproved { get; set; }
    public string?
    AvatarUrl { get; set; }
}
