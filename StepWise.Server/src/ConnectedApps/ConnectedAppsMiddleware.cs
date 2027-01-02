using StepWise.Api;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace StepWise.ConnectedApps;

internal static class ConnectedAppRoutes {
    public const string Api = "/api/v1/connected-apps";
    public const string Consent = Api + "/consent";
    public const string Connect = "/connect";
    public const string Authorize = Connect + "/authorize";
    public const string Token = Connect + "/token";
    public const string Settings = Connect + "/apps";
    public const string AuthorizationServer = "/.well-known/oauth-authorization-server";
    public const string OpenIdConfiguration = "/.well-known/openid-configuration";
    public const string JsonWebKeys = "/.well-known/jwks";

    private static readonly PathString[] Prefixes = [Api, Connect, AuthorizationServer, OpenIdConfiguration, JsonWebKeys];

    public static bool Matches(HttpContext context) {
        foreach (var prefix in Prefixes)
            if (context.Request.Path.StartsWithSegments(prefix))
                return true;
        return false;
    }
}

internal class ConnectedAppsMiddleware(RequestDelegate next, ConnectedAppsRegistration? registration = null) {
    public Task InvokeAsync(HttpContext context) {
        var request = context.Request;
        if (registration is null || !request.IsHttps ||
            !string.Equals(request.Host.Value, registration.Issuer.Authority, StringComparison.OrdinalIgnoreCase)) {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return Task.CompletedTask;
        }

        context.Response.Headers.ProtectBrowserInteraction();

        // This second authorization URI may only restore a cached request, never start or submit one.
        if (request.Path.StartsWithSegments(ConnectedAppRoutes.Consent) &&
            (!HttpMethods.IsGet(request.Method) || string.IsNullOrEmpty(request.Query[Parameters.RequestUri]))) {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            return Task.CompletedTask;
        }

        return next(context);
    }
}
