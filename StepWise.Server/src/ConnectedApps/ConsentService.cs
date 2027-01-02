using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.DataProtection;
using OpenIddict.Abstractions;
using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.Services;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace StepWise.ConnectedApps;

public class ConsentService(
    ConnectedAppsRegistration registration,
    AuthService auth,
    OrganizationService organizations,
    IAntiforgery antiforgery,
    IDataProtectionProvider protection) {
    private readonly ITimeLimitedDataProtector _protector =
        protection.CreateProtector("StepWise.ConnectedApps.Consent").ToTimeLimitedDataProtector();

    public async Task<int?> GetEligibleOrgIdAsync(Guid userId, CancellationToken ct) {
        var orgId = await organizations.GetSoleMembershipOrgIdAsync(userId, ct);
        return orgId is not null && await auth.CanSignInAsync(userId) ? orgId : null;
    }

    public async Task<ConnectedAppConsentDto> CreateAsync(HttpContext context, OpenIddictRequest request,
        ApplicationUser user, int orgId) {
        var csrf = antiforgery.GetAndStoreTokens(context);
        return new ConnectedAppConsentDto {
            ClientId = request.ClientId!,
            RequestUri = request.RequestUri!,
            Interaction = _protector.Protect(Binding(request, user.Id, orgId), TimeSpan.FromMinutes(5)),
            FormFieldName = csrf.FormFieldName,
            RequestToken = csrf.RequestToken!,
            Account = user.Email ?? user.UserName!,
            OrgName = await organizations.GetNameAsync(orgId, context.RequestAborted),
            AppName = registration.Client.Name,
            Resource = registration.Resource.AbsoluteUri,
            AccessTokenLifetimeSeconds = registration.AccessTokenLifetime.TotalSeconds,
            RefreshTokenLifetimeSeconds = request.HasScope(Scopes.OfflineAccess)
                ? registration.RefreshTokenLifetime.TotalSeconds : null,
        };
    }

    public async Task<string?> ReadDecisionAsync(HttpContext context, OpenIddictRequest request, Guid userId, int orgId) {
        if (!await antiforgery.IsRequestValidAsync(context))
            return null;

        // OpenIddict restores the protocol request. Only the interaction and decision come from the form.
        var form = await context.Request.ReadFormAsync(context.RequestAborted);
        try {
            if (_protector.Unprotect(form["interaction"].ToString()) != Binding(request, userId, orgId))
                return null;
        }
        catch (CryptographicException) {
            return null;
        }

        return form["decision"].ToString();
    }

    private static string Binding(OpenIddictRequest request, Guid userId, int orgId) =>
        JsonSerializer.Serialize(new { request.RequestUri, Id = userId, orgId });
}
