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
    public string?
    AvatarUrl { get; set; }
}

public class UserOrgMembership {
    public Organization?
    Org { get; init; }
    public int
    OrgId { get; init; }
    public ApplicationUser?
    User { get; init; }
    public Guid
    UserId { get; init; }
    public required bool
    IsPrimary { get; init; }
}