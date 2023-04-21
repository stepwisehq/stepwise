using System.Text.Encodings.Web;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace StepWise.Security;


public class AnonAuthenticationOptions : AuthenticationSchemeOptions {};

public class AnonAuthenticationHandler : AuthenticationHandler<AnonAuthenticationOptions> {
    public AnonAuthenticationHandler(
        IOptionsMonitor<AnonAuthenticationOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        ISystemClock clock) : base(options, logger, encoder, clock) {}

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (Request.Cookies["AUTH"] != null) return Task.FromResult(AuthenticateResult.Fail("Nope"));

        // If the session is valid, return success:
        Console.WriteLine("Anon signin");
        var principal = new ClaimsPrincipal(new ClaimsIdentity("anonymous"));
        var ticket = new AuthenticationTicket(principal, this.Scheme.Name);

        return Task.FromResult(AuthenticateResult.Success(ticket));

        // If the token is missing or the session is invalid, return failure:
        // return AuthenticateResult.Fail("Authentication failed");
    }

}