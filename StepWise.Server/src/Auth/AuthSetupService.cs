using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using StepWise.Data.Interceptors;
using StepWise.Data.Models;
using StepWise.Dto;

namespace StepWise.Auth;

public class ApprovedUserConfirmation : IUserConfirmation<ApplicationUser> {
    public async Task<bool> IsConfirmedAsync(UserManager<ApplicationUser> manager, ApplicationUser user) =>
        user.IsAccountApproved || await manager.IsEmailConfirmedAsync(user);
}

public class AuthSetupService(StepWiseDbContext db, UserManager<ApplicationUser> users) {
    public async Task<bool> IsRequiredAsync() => !await db.UserOrgMemberships.AnyAsync();

    public async Task<(ApplicationUser? User, IdentityResult? Result)> CreateAsync(AuthSetupDto dto) {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var organization = await db.Orgs.TagWith(UpdateTags.ForUpdate).SingleAsync(org => org.Key == "default");
        if (!await IsRequiredAsync()) return (null, null);

        var user = new ApplicationUser {
            UserName = dto.Email,
            Email = dto.Email,
            OrgId = organization.Id,
            IsSysAdmin = true,
            IsAccountApproved = true,
            OrgMemberships = [new() { OrgId = organization.Id, IsPrimary = true }],
        };
        var result = await users.CreateAsync(user, dto.Password);
        if (!result.Succeeded) return (null, result);

        await transaction.CommitAsync();
        return (user, result);
    }
}
