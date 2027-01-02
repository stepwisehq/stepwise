using Microsoft.AspNetCore.Authentication;
using ModelContextProtocol.AspNetCore;
using ModelContextProtocol.AspNetCore.Authentication;
using OpenIddict.Abstractions;
using OpenIddict.Validation.AspNetCore;
using StepWise.Api;
using StepWise.ConnectedApps;
using StepWise.Security;
using StepWise.Server;
using StepWise.Services;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace StepWise.Mcp;

public static class McpFeature {
    public const string ResourcePath = "/mcp";
    private const string MetadataPath = "/.well-known/oauth-protected-resource" + ResourcePath;
    private const string Scheme = McpAuthenticationDefaults.AuthenticationScheme;

    public static IMcpServerBuilder? AddStepWiseMcp(this IServiceCollection services, IConfiguration configuration,
        ConnectedAppsRegistration? registration) {
        if (!configuration.GetValue<bool>("Mcp:Enabled")) return null;
        if (registration is null)
            throw new InvalidOperationException("Mcp:Enabled requires ConnectedApps:Enabled.");

        services.AddSingleton(new McpEndpoint(registration.Issuer));
        services.AddOpenIddict().AddValidation(validation => {
            validation.UseLocalServer();
            validation.AddAudiences(registration.Resource.AbsoluteUri)
                .EnableAuthorizationEntryValidation()
                .EnableTokenEntryValidation();
            validation.UseAspNetCore()
                .DisableAccessTokenExtractionFromBodyForm()
                .DisableAccessTokenExtractionFromQueryString();
        });
        services.AddAuthentication().AddMcp(options => {
            options.ForwardAuthenticate = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme;
            options.ResourceMetadataUri = new(registration.Issuer, MetadataPath);
            options.ResourceMetadata = new() {
                Resource = registration.Resource.AbsoluteUri,
                AuthorizationServers = [registration.Issuer.AbsoluteUri],
                BearerMethodsSupported = ["header"]
            };
        });
        services.AddAuthorizationBuilder().AddPolicy(Scheme, policy =>
            policy.AddAuthenticationSchemes(Scheme).RequireAuthenticatedUser());

        return services.AddMcpServer()
            .WithHttpTransport(options => options.SessionMode = HttpServerSessionMode.Stateless);
    }

    public static void UseMcpOrigin(this WebApplication app) {
        var issuer = app.Services.GetService<McpEndpoint>()?.Issuer;
        var origin = issuer?.GetLeftPart(UriPartial.Authority);
        app.Use(async (context, next) => {
            var request = context.Request;
            if (request.Path.StartsWithSegments(ResourcePath) || request.Path == MetadataPath) {
                if (issuer is null || !request.IsHttps ||
                    !string.Equals(request.Host.Value, issuer.Authority, StringComparison.OrdinalIgnoreCase)) {
                    context.Response.StatusCode = StatusCodes.Status404NotFound;
                    return;
                }
                if (request.Headers.TryGetValue("Origin", out var value) &&
                    !string.Equals(value, origin, StringComparison.OrdinalIgnoreCase)) {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return;
                }
            }
            await next(context);
        });
    }

    public static void UseMcpContext(this IApplicationBuilder app) {
        app.UseWhen(context => context.GetEndpoint()?.Metadata.GetMetadata<McpEndpoint>() is not null,
            branch => branch.UseMiddleware<McpContext>());
    }

    public static void MapStepWiseMcp(this IEndpointRouteBuilder app) {
        if (app.ServiceProvider.GetService<McpEndpoint>() is not { } endpoint) return;

        var group = app.MapGroup(ResourcePath)
            .WithMetadata(endpoint, new SkipApiDefaultsAttribute())
            .RequireAuthorization(Scheme);
        group.MapMcp();

        // Stateless transport maps only POST. Codex also probes GET for the challenge.
        group.Map("", (HttpRequest request, HttpResponse response) => {
            if (HttpMethods.IsPost(request.Method))
                return Results.StatusCode(StatusCodes.Status415UnsupportedMediaType);

            response.Headers.Allow = HttpMethods.Post;
            return Results.StatusCode(StatusCodes.Status405MethodNotAllowed);
        }).ExcludeFromDescription();
    }

    private record McpEndpoint(Uri Issuer);

    private class McpContext(RequestDelegate next) {
        public async Task InvokeAsync(HttpContext context, ConnectedAppsRegistration registration, ConnectionGrants grants,
            AuthService auth, OrganizationService organizations, UserAccessor user, OrgAccessor org) {
            var token = context.User;
            var ct = context.RequestAborted;
            if (token.GetClaims(Claims.Issuer) is not [var issuer] || issuer != registration.Issuer.AbsoluteUri ||
                token.GetAudiences() is not [var audience] || audience != registration.Resource.AbsoluteUri ||
                token.GetPresenters() is not [var presenter] || presenter != registration.Client.Id ||
                token.GetTokenId() is null || !Guid.TryParse(token.GetAuthorizationId(), out var grantId) ||
                token.GetClaims(Claims.Subject) is not [var subject] || !Guid.TryParse(subject, out var userId) ||
                token.GetClaims(SWClaimTypes.Org) is not [var organization] || !int.TryParse(organization, out var orgId) ||
                !await grants.IsValidAsync(grantId, userId, orgId, presenter, ct)) {
                await context.ChallengeAsync(Scheme);
                return;
            }

            if (!await organizations.HasMembershipAsync(userId, orgId, ct) ||
                await auth.GetEligiblePrincipalAsync(userId) is not { } principal) {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }

            principal.SetClaim(SWClaimTypes.Org, organization);
            context.User = principal;
            user.SetUser(principal);
            org.Id = orgId;
            await next(context);
        }
    }
}
