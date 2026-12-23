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
using StepWise.Security;
using StepWise.Services;
using static OpenIddict.Abstractions.OpenIddictConstants;
using Properties = OpenIddict.Server.AspNetCore.OpenIddictServerAspNetCoreConstants.Properties;

namespace StepWise.ConnectedApps;

public class ConnectionEndpoints(
    ConnectedAppsRegistration registration,
    ConnectionGrants grants,
    AuthService auth,
    OrganizationService organizations,
    OpenIddictApplicationManager<ConnectedApplication> applications,
    OpenIddictTokenManager<ConnectedToken> tokens,
    IAntiforgery antiforgery,
    IDataProtectionProvider protection) {
    private const string Scheme = OpenIddictServerAspNetCoreDefaults.AuthenticationScheme;

    public async Task<IResult> AuthorizeAsync(HttpContext context) {
        var request = context.GetOpenIddictServerRequest()!;
        if (request.RequestUri is null)
            return Restart();

        var ct = context.RequestAborted;
        var isPost = HttpMethods.IsPost(context.Request.Method);
        var user = await auth.GetBrowserUserAsync(context);
        if (user is null)
            return isPost ? Restart() : Login(QueryHelpers.AddQueryString("/connect/authorize", new Dictionary<string, string?> {
                [Parameters.ClientId] = request.ClientId, [Parameters.RequestUri] = request.RequestUri
            }));

        if (await organizations.GetSoleMembershipOrgIdAsync(user.Id, ct) is not int orgId ||
            !await auth.CanSignInAsync(user.Id))
            return await DenyAsync(context);

        var protector = protection.CreateProtector("StepWise.ConnectedApps.Consent").ToTimeLimitedDataProtector();
        var binding = JsonSerializer.Serialize(new { request.RequestUri, user.Id, orgId });
        if (!isPost)
            return new RazorComponentResult<Consent>(new {
                Csrf = antiforgery.GetAndStoreTokens(context),
                Account = user.Email ?? user.UserName,
                OrgName = await organizations.GetNameAsync(orgId, ct), request.RequestUri,
                CanRenew = request.HasScope(Scopes.OfflineAccess),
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

        return await ApproveAsync(user.Id, orgId, request, ct);
    }

    private async Task<IResult> ApproveAsync(Guid userId, int orgId, OpenIddictRequest request, CancellationToken ct) {
        var app = await applications.FindByClientIdAsync(registration.Client.Id, ct);
        var grantId = await grants.ApproveAsync(app!.Id, userId, orgId, ct);
        var identity = new ClaimsIdentity(Scheme);
        identity.SetClaim(Claims.Subject, userId.ToString())
            .SetClaim(SWClaimTypes.Org, orgId.ToString())
            .SetAuthorizationId(grantId.ToString())
            .SetScopes(request.GetScopes())
            .SetResources(registration.Resource.AbsoluteUri)
            .SetDestinations(claim => claim.Type is Claims.Subject or SWClaimTypes.Org ? [Destinations.AccessToken] : []);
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
        var principal = (await context.AuthenticateAsync(Scheme)).Principal;
        if (principal is null || !Guid.TryParse(principal.GetClaim(Claims.Subject), out var userId) ||
            !Guid.TryParse(principal.GetAuthorizationId(), out var grantId) ||
            !int.TryParse(principal.GetClaim(SWClaimTypes.Org), out var orgId) ||
            principal.GetResources() is not [var resource] || resource != registration.Resource.AbsoluteUri ||
            !await grants.IsValidAsync(grantId, userId, orgId, registration.Client.Id, ct) ||
            !await organizations.HasMembershipAsync(userId, orgId, ct) ||
            !await auth.CanSignInAsync(userId))
            return Error(Errors.InvalidGrant);

        return Results.SignIn(principal, authenticationScheme: Scheme);
    }

    public async Task<IResult> ListAsync(HttpContext context) {
        var user = await auth.GetBrowserUserAsync(context);
        if (user is null)
            return Login("/connect/apps");

        return new RazorComponentResult<Connections>(new {
            Csrf = antiforgery.GetAndStoreTokens(context),
            Apps = await grants.ListAsync(user.Id, context.RequestAborted)
        });
    }

    public async Task<IResult> DisconnectAsync(HttpContext context) {
        if (await auth.GetBrowserUserAsync(context) is not { } user ||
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
