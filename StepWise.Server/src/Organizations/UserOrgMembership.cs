namespace StepWise.Data.Models;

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