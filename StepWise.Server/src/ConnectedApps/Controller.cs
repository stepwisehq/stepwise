using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StepWise.Api;
using StepWise.ConnectedApps;
using StepWise.Dto;
using StepWise.Services;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace StepWise.Server.Controllers;

[ApiController]
[Route(ConnectedAppRoutes.Api)]
[SkipApiDefaults]
[ProducesErrorResponseType(typeof(void))]
[ProducesResponseType(404)]
public class ConnectedAppsController(
    AuthService auth,
    ConnectionGrants grants,
    ConsentService consent,
    IAntiforgery antiforgery) : ControllerBase {

    [HttpGet(Name = "ConnectedAppList")]
    [ProducesResponseType(typeof(ConnectedAppsDto), 200, "application/json")]
    [ProducesResponseType(401)]
    public async Task<ActionResult<ConnectedAppsDto>> List(CancellationToken ct) {
        if (await auth.GetBrowserUserAsync(HttpContext) is not { } user)
            return Unauthorized();

        return new ConnectedAppsDto {
            Apps = await grants.ListAsync(user.Id, ct),
            RequestToken = antiforgery.GetAndStoreTokens(HttpContext).RequestToken!,
        };
    }

    [HttpDelete("{grantId:guid}", Name = "ConnectedAppDisconnect")]
    [ProducesResponseType(204)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(typeof(string), 409, "application/json")]
    public async Task<IActionResult> Disconnect(Guid grantId,
        [Required, FromHeader(Name = "RequestVerificationToken")] string requestVerificationToken, CancellationToken ct) {
        if (await auth.GetBrowserUserAsync(HttpContext) is not { } user)
            return Unauthorized();
        if (!ModelState.IsValid || !await antiforgery.IsRequestValidAsync(HttpContext))
            return BadRequest();

        if (!await grants.DisconnectAsync(grantId, user.Id, ct))
            return new JsonResult("Could not confirm disconnection. Reload connected apps and try again.") {
                StatusCode = StatusCodes.Status409Conflict,
            };

        return NoContent();
    }

    [AllowAnonymous]
    [HttpGet(ConnectedAppRoutes.Consent, Name = "ConnectedAppConsent")]
    [ProducesResponseType(typeof(ConnectedAppConsentDto), 200, "application/json")]
    [ProducesResponseType(400)]
    [ProducesResponseType(409)]
    public async Task<ActionResult<ConnectedAppConsentDto>> GetConsent(
        [Required, FromQuery(Name = Parameters.ClientId)] string clientId,
        [Required, FromQuery(Name = Parameters.RequestUri)] string requestUri, CancellationToken ct) {
        var request = HttpContext.GetOpenIddictServerRequest();
        if (!ModelState.IsValid || request?.ClientId != clientId || request.RequestUri != requestUri)
            return BadRequest();

        // Only a browser navigation can resume sign-in or deliver an OAuth denial.
        if (await auth.GetBrowserUserAsync(HttpContext) is not { } user ||
            await consent.GetEligibleOrgIdAsync(user.Id, ct) is not int orgId)
            return Conflict();

        return await consent.CreateAsync(HttpContext, request, user, orgId);
    }
}
