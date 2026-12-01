using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using StepWise.Security;

namespace StepWise.Server.Tests;

public static class AuthorizationTestAuthentication
{
    public static IServiceCollection AddAuthorizationTestAuthentication(this IServiceCollection services)
    {
        services.AddAuthentication()
            .AddScheme<AuthenticationSchemeOptions, AuthorizationTestAuthenticationHandler>(
                AuthorizationTestAuthenticationHandler.AuthenticationScheme,
                _ => { });
        services.PostConfigure<CookieAuthenticationOptions>(
            IdentityConstants.ApplicationScheme,
            options =>
            {
                var defaultSelector = options.ForwardDefaultSelector;
                options.ForwardDefaultSelector = context =>
                    context.Request.Headers.ContainsKey(AuthorizationTestAuthenticationHandler.UserIdHeader)
                        ? AuthorizationTestAuthenticationHandler.AuthenticationScheme
                        : defaultSelector?.Invoke(context);
            });
        return services;
    }
}

public class AuthorizationTestAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string AuthenticationScheme = "StepWise.AuthorizationTest";
    public const string UserIdHeader = "x-test-user-id";
    public const string EmailHeader = "x-test-user-email";
    public const string OrganizationIdHeader = "x-test-org-id";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Guid.TryParse(Request.Headers[UserIdHeader], out var userId))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var email = Request.Headers[EmailHeader].ToString();
        var claims = new List<Claim>
        {
            new(SWClaimTypes.Id, userId.ToString()),
            new(SWClaimTypes.UserName, email),
            new(SWClaimTypes.Email, email),
        };
        claims.AddRange(Request.Headers[OrganizationIdHeader]
            .Select(organizationId => new Claim(SWClaimTypes.Org, organizationId!)));

        var identity = new ClaimsIdentity(claims, AuthenticationScheme, SWClaimTypes.UserName, SWClaimTypes.Role);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), AuthenticationScheme);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
