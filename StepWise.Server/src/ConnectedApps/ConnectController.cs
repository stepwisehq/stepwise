using System.Security.Claims;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using OpenIddict.Abstractions;
using OpenIddict.Core;
using OpenIddict.Server.AspNetCore;
using StepWise.ConnectedApps;
using StepWise.Security;
using StepWise.Services;
using static OpenIddict.Abstractions.OpenIddictConstants;
using Properties = OpenIddict.Server.AspNetCore.OpenIddictServerAspNetCoreConstants.Properties;

namespace StepWise.Server.Controllers;

[AllowAnonymous]
[ApiExplorerSettings(IgnoreApi = true)]
public class ConnectController(
    ConnectedAppsRegistration registration,
    ConnectionGrants grants,
    ConsentService consent,
    AuthService auth,
    OrganizationService organizations,
    OpenIddictApplicationManager<ConnectedApplication> applications,
    OpenIddictTokenManager<ConnectedToken> tokens) : ControllerBase {
    private const string Scheme = OpenIddictServerAspNetCoreDefaults.AuthenticationScheme;

    [HttpGet(ConnectedAppRoutes.Settings)]
    public async Task<IActionResult> OpenSettings() =>
        await auth.GetBrowserUserAsync(HttpContext) is null
            ? Login(ConnectedAppRoutes.Settings)
            : LocalRedirect("/settings/connected-apps");

    [HttpGet(ConnectedAppRoutes.Authorize)]
    [HttpPost(ConnectedAppRoutes.Authorize)]
    public async Task<IActionResult> Authorize(CancellationToken ct) {
        var request = HttpContext.GetOpenIddictServerRequest();
        if (request?.RequestUri is null)
            return Restart();

        var isGet = HttpMethods.IsGet(Request.Method);
        if (await auth.GetBrowserUserAsync(HttpContext) is not { } user)
            return isGet ? Login(WithRequest(ConnectedAppRoutes.Authorize)) : Restart();

        if (await consent.GetEligibleOrgIdAsync(user.Id, ct) is not int orgId)
            return await DenyAsync(ct);

        if (isGet)
            return LocalRedirect(WithRequest("/auth/consent"));

        var decision = await consent.ReadDecisionAsync(HttpContext, request, user.Id, orgId);
        return decision switch {
            "approve" => await ApproveAsync(user.Id, orgId, request, ct),
            "deny" => await DenyAsync(ct),
            _ => Restart(),
        };

        string WithRequest(string path) => QueryHelpers.AddQueryString(path, new Dictionary<string, string?> {
            [Parameters.ClientId] = request.ClientId, [Parameters.RequestUri] = request.RequestUri
        });
    }

    [HttpPost(ConnectedAppRoutes.Token)]
    public async Task<IActionResult> Exchange(CancellationToken ct) {
        var principal = (await HttpContext.AuthenticateAsync(Scheme)).Principal;
        if (principal is null || !Guid.TryParse(principal.GetClaim(Claims.Subject), out var userId) ||
            !Guid.TryParse(principal.GetAuthorizationId(), out var grantId) ||
            !int.TryParse(principal.GetClaim(SWClaimTypes.Org), out var orgId) ||
            principal.GetResources() is not [var resource] || resource != registration.Resource.AbsoluteUri ||
            !await grants.IsValidAsync(grantId, userId, orgId, registration.Client.Id, ct) ||
            !await organizations.HasMembershipAsync(userId, orgId, ct) ||
            !await auth.CanSignInAsync(userId))
            return Error(Errors.InvalidGrant);

        return SignIn(principal, Scheme);
    }

    private async Task<IActionResult> ApproveAsync(Guid userId, int orgId, OpenIddictRequest request, CancellationToken ct) {
        var app = await applications.FindByClientIdAsync(registration.Client.Id, ct);
        var grantId = await grants.ApproveAsync(app!.Id, userId, orgId, ct);
        var identity = new ClaimsIdentity(Scheme);
        identity.SetClaim(Claims.Subject, userId.ToString())
            .SetClaim(SWClaimTypes.Org, orgId.ToString())
            .SetAuthorizationId(grantId.ToString())
            .SetScopes(request.GetScopes())
            .SetResources(registration.Resource.AbsoluteUri)
            .SetDestinations(claim => claim.Type is Claims.Subject or SWClaimTypes.Org ? [Destinations.AccessToken] : []);
        return SignIn(new ClaimsPrincipal(identity), Scheme);
    }

    private async Task<IActionResult> DenyAsync(CancellationToken ct) {
        // Sign-in consumes a cached request automatically, but a challenge does not.
        var result = await HttpContext.AuthenticateAsync(Scheme);
        var principal = result.Properties?.GetParameter<ClaimsPrincipal>(Properties.RequestTokenPrincipal);
        if (principal?.GetTokenId() is not { } id || await tokens.FindByIdAsync(id, ct) is not { } token ||
            !await tokens.TryRedeemAsync(token, ct))
            return Restart();
        return Error(Errors.AccessDenied);
    }

    private LocalRedirectResult Login(string path) =>
        LocalRedirect(QueryHelpers.AddQueryString("/auth/login", "returnUrl", path));

    private BadRequestObjectResult Restart() =>
        BadRequest("This approval is no longer valid. Restart from the app.");

    private ForbidResult Error(string error) =>
        Forbid(new AuthenticationProperties { Items = { [Properties.Error] = error } }, Scheme);
}
