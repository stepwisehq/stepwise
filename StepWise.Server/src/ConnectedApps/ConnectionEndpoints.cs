using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.WebUtilities;
using OpenIddict.Abstractions;
using OpenIddict.Core;
using OpenIddict.Server.AspNetCore;
using StepWise.Auth;
using StepWise.Configuration.Options;
using StepWise.Security;
using StepWise.Services;
using static OpenIddict.Abstractions.OpenIddictConstants;
using static OpenIddict.Server.OpenIddictServerEvents;
using Properties = OpenIddict.Server.AspNetCore.OpenIddictServerAspNetCoreConstants.Properties;

namespace StepWise.ConnectedApps;

public class ConnectionEndpoints(
    ConnectedAppsRegistration registration,
    ConnectionGrants grants,
    DelegationPolicy policy,
    OrganizationService organizations,
    OpenIddictApplicationManager<ConnectedApplication> applications,
    OpenIddictTokenManager<ConnectedToken> tokens,
    IAntiforgery antiforgery,
    IDataProtectionProvider protection) {
    private const string Scheme = OpenIddictServerAspNetCoreDefaults.AuthenticationScheme;
    private const string Revision = "policy_revision";
    private const string Deadline = "approval_deadline";

    public async Task<IResult> AuthorizeAsync(HttpContext context) {
        var request = context.GetOpenIddictServerRequest()!;
        if (request.RequestUri is null)
            return Restart();

        var ct = context.RequestAborted;
        var isPost = HttpMethods.IsPost(context.Request.Method);
        var user = await policy.GetBrowserUserAsync(context);
        if (user is null)
            return isPost ? Restart() : Login(QueryHelpers.AddQueryString("/connect/authorize", new Dictionary<string, string?> {
                [Parameters.ClientId] = request.ClientId, [Parameters.RequestUri] = request.RequestUri
            }));

        if (await organizations.GetSoleMembershipOrgIdAsync(user.Id, ct) is not int orgId ||
            await policy.GetEligiblePolicyAsync(user.Id, orgId) is not { } current)
            return await DenyAsync(context);

        var protector = protection.CreateProtector("StepWise.ConnectedApps.Consent").ToTimeLimitedDataProtector();
        var binding = JsonSerializer.Serialize(new { request.RequestUri, user.Id, current });
        if (!isPost)
            return new RazorComponentResult<Consent>(new {
                Csrf = antiforgery.GetAndStoreTokens(context),
                Client = registration.Client, registration.Resource, Account = user.Email ?? user.UserName,
                OrgName = await organizations.GetNameAsync(orgId, ct), request.RequestUri,
                Interaction = protector.Protect(binding, TimeSpan.FromMinutes(5))
            });

        // OpenIddict restores the cached protocol request; only UI fields come from this POST.
        if (!await antiforgery.IsRequestValidAsync(context))
            return Restart();
        var form = await context.Request.ReadFormAsync(ct);
        try {
            if (protector.Unprotect(form["interaction"].ToString()) != binding)
                return Restart();
        }
        catch (CryptographicException) {
            return Restart();
        }

        if (form["decision"] == "deny")
            return await DenyAsync(context);
        if (form["decision"] != "approve")
            return Restart();

        return await ApproveAsync(user.Id, current, ct);
    }

    private async Task<IResult> ApproveAsync(Guid userId, OrganizationSignInPolicy current, CancellationToken ct) {
        var app = await applications.FindByClientIdAsync(registration.Client.Id, ct);
        var grantId = await grants.ApproveAsync(app!.Id, userId, current.OrgId, ct);
        var identity = new ClaimsIdentity(Scheme);
        identity.SetClaim(Claims.Subject, userId.ToString())
            .SetClaim(SWClaimTypes.Org, current.OrgId.ToString())
            .SetClaim(Revision, current.Revision)
            .SetClaim(Deadline, current.AccessUntil?.ToUnixTimeSeconds())
            .SetAuthorizationId(grantId.ToString())
            .SetResources(registration.Resource.AbsoluteUri)
            .SetDestinations(claim => claim.Type is Claims.Subject or SWClaimTypes.Org or Revision ? [Destinations.AccessToken] : []);
        return Results.SignIn(new ClaimsPrincipal(identity), authenticationScheme: Scheme);
    }

    private async Task<IResult> DenyAsync(HttpContext context) {
        // Sign-in consumes a cached request automatically, but a challenge does not.
        var result = await context.AuthenticateAsync(Scheme);
        var principal = result.Properties?.GetParameter<ClaimsPrincipal>(Properties.RequestTokenPrincipal);
        var ct = context.RequestAborted;
        if (principal?.GetTokenId() is not { } id || await tokens.FindByIdAsync(id, ct) is not { } token ||
            !await tokens.TryRedeemAsync(token, ct))
            return Restart();
        return Error(Errors.AccessDenied);
    }

    public async Task<IResult> ExchangeAsync(HttpContext context) {
        var ct = context.RequestAborted;
        var code = (await context.AuthenticateAsync(Scheme)).Principal;
        if (code is null || !Guid.TryParse(code.GetClaim(Claims.Subject), out var userId) ||
            !Guid.TryParse(code.GetAuthorizationId(), out var grantId) ||
            !int.TryParse(code.GetClaim(SWClaimTypes.Org), out var orgId) ||
            code.GetResources() is not [var resource] || resource != registration.Resource.AbsoluteUri ||
            !await grants.IsValidAsync(grantId, userId, orgId, registration.Client.Id, ct) ||
            !await organizations.HasMembershipAsync(userId, orgId, ct) ||
            await policy.GetEligiblePolicyAsync(userId, orgId) is not { } current ||
            current.Revision != code.GetClaim(Revision))
            return Error(Errors.InvalidGrant);

        return Results.SignIn(code, authenticationScheme: Scheme);
    }

    // OpenIddict sets relative lifetimes when preparing each token, after endpoint sign-in.
    internal static ValueTask CapExpiration(ProcessSignInContext context) {
        if (context.Principal?.GetClaim(Deadline) is not { } value)
            return default;

        var deadline = DateTimeOffset.FromUnixTimeSeconds(long.Parse(value));
        var token = context.AccessTokenPrincipal ?? context.AuthorizationCodePrincipal;
        if (deadline <= context.Options.TimeProvider.GetUtcNow())
            context.Reject(Errors.InvalidGrant);
        else if (token?.GetExpirationDate() > deadline)
            token.SetExpirationDate(deadline);
        return default;
    }

    public async Task<IResult> ListAsync(HttpContext context) {
        var user = await policy.GetBrowserUserAsync(context);
        if (user is null)
            return Login("/connect/apps");

        return new RazorComponentResult<Connections>(new {
            Csrf = antiforgery.GetAndStoreTokens(context),
            Apps = await grants.ListAsync(user.Id, context.RequestAborted)
        });
    }

    public async Task<IResult> DisconnectAsync(HttpContext context) {
        if (await policy.GetBrowserUserAsync(context) is not { } user ||
            !await antiforgery.IsRequestValidAsync(context))
            return Results.BadRequest();

        var form = await context.Request.ReadFormAsync(context.RequestAborted);
        if (!Guid.TryParse(form["grantId"], out var id) || !await grants.DisconnectAsync(id, user.Id, context.RequestAborted))
            return Results.Conflict("Could not confirm disconnection. Reload connected apps and try again.");
        return Results.LocalRedirect("/connect/apps");
    }

    private static IResult Login(string path) =>
        Results.LocalRedirect(QueryHelpers.AddQueryString("/auth/login", "returnUrl", path));

    private static IResult Restart() => Results.BadRequest("This approval is no longer valid. Restart from the app.");

    private static IResult Error(string error) => Results.Forbid(
        new AuthenticationProperties { Items = { [Properties.Error] = error } }, [Scheme]);
}
