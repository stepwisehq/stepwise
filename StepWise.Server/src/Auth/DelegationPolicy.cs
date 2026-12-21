using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using StepWise.Configuration.Options;
using StepWise.Data.Models;

namespace StepWise.Auth;

public class DelegationPolicy(SignInManager<ApplicationUser> signIn, IOptionsSnapshot<AuthOptions> options) {
    public async Task<ApplicationUser?> GetBrowserUserAsync(HttpContext context) {
        // The application scheme can forward to a different handler.
        var result = await context.AuthenticateAsync(IdentityConstants.ApplicationScheme);
        return result.Ticket?.AuthenticationScheme == IdentityConstants.ApplicationScheme
            ? await signIn.ValidateSecurityStampAsync(result.Principal)
            : null;
    }

    public async Task<OrganizationSignInPolicy?> GetEligiblePolicyAsync(Guid userId, int orgId) {
        var user = await signIn.UserManager.FindByIdAsync(userId.ToString());
        if (user is null || !await signIn.CanSignInAsync(user) || await signIn.UserManager.IsLockedOutAsync(user))
            return null;

        var policy = options.Value.OrganizationPolicy;
        if (policy is null || policy.OrgId != orgId)
            return new(orgId, "identity", false);

        // Global Google login is not proof of organization SSO.
        return policy.RequiresSso || string.IsNullOrWhiteSpace(policy.Revision) || policy.AccessUntil <= DateTimeOffset.UtcNow
            ? null : policy;
    }
}
