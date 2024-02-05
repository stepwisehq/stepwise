using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StepWise.Data.Models;
using StepWise.Security;

namespace StepWise.Server.Auth;

public class SwUserClaimsPrincipalFactory(
    UserManager<ApplicationUser> userManager,
    IOptions<IdentityOptions> optionsAccessor,
    StepWiseDbContext db)
    : UserClaimsPrincipalFactory<ApplicationUser>(userManager, optionsAccessor)
{
    private StepWiseDbContext _db = db;

    public override async Task<ClaimsPrincipal> CreateAsync(ApplicationUser user)
    {
        var principal = await base.CreateAsync(user);
        var claims = new List<Claim>();

        if (!String.IsNullOrEmpty(user.AvatarUrl)) claims.Add(new(SWClaimTypes.Picture, user.AvatarUrl));

        var orgMemberships = await _db.UserOrgMemberships.Where(m => m.UserId == user.Id).ToListAsync();
        claims.AddRange(orgMemberships.Select(m => new Claim(SWClaimTypes.Org, m.OrgId.ToString())).ToList());

        if (user.OrgId is not null) claims.Add(new(SWClaimTypes.Org, $"{user.OrgId}"));

        var orgs = await _db.UserOrgMemberships.Where(m => m.UserId == principal.GetId()).ToListAsync();
        claims.AddRange(orgs.Select(o => new Claim(SWClaimTypes.Org, $"{o.OrgId}")).ToList());

        if (user.IsSysAdmin) claims.Add(new(SWClaimTypes.Role, "SysAdmin"));

        ((ClaimsIdentity)principal.Identity)?.AddClaims(claims);
        return principal;
    }
}