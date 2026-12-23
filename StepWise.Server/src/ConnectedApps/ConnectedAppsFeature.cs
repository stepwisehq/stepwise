using Microsoft.EntityFrameworkCore;
using OpenIddict.Abstractions;
using OpenIddict.Core;
using OpenIddict.EntityFrameworkCore.Models;
using StepWise.Data.Models;
using StepWise.Mcp;
using static OpenIddict.Abstractions.OpenIddictConstants;
using static OpenIddict.Server.OpenIddictServerEvents;

namespace StepWise.ConnectedApps;

public class ConnectedApplication : OpenIddictEntityFrameworkCoreApplication<Guid, ConnectionGrant, ConnectedToken>;
public class ConnectedToken : OpenIddictEntityFrameworkCoreToken<Guid, ConnectedApplication, ConnectionGrant>;

public class ConnectionGrant : OpenIddictEntityFrameworkCoreAuthorization<Guid, ConnectedApplication, ConnectedToken> {
    public const string ActiveIndex = "ux_active_connection";
    public int? OrgId { get; set; }
}

public record NativeClient(string Id, string Name, Uri Callback);
public record ConnectedAppsRegistration(Uri Issuer, Uri Resource, NativeClient Client,
    TimeSpan AccessTokenLifetime, TimeSpan RefreshTokenLifetime);

public static class ConnectedAppsFeature {
    internal static readonly TimeSpan MaximumRefreshTokenLifetime = TimeSpan.FromDays(30);

    public static ModelBuilder ConfigureConnectedApps(this ModelBuilder builder) {
        builder.UseOpenIddict<ConnectedApplication, ConnectionGrant, OpenIddictEntityFrameworkCoreScope<Guid>, ConnectedToken, Guid>();

        var grant = builder.Entity<ConnectionGrant>();
        grant.HasOne<Organization>().WithMany().HasForeignKey(g => g.OrgId).OnDelete(DeleteBehavior.Restrict);
        grant.ToTable(table => table.HasCheckConstraint("ck_permanent_connection",
            "type <> 'permanent' OR (org_id IS NOT NULL AND application_id IS NOT NULL AND subject IS NOT NULL)"));
        grant.HasIndex("ApplicationId", nameof(ConnectionGrant.Subject), nameof(ConnectionGrant.OrgId))
            .IsUnique().HasDatabaseName(ConnectionGrant.ActiveIndex)
            .HasFilter("type = 'permanent' AND status = 'valid'");
        return builder;
    }

    public static ConnectedAppsRegistration? AddStepWiseConnectedApps(this IServiceCollection services, IConfiguration configuration,
        IHostEnvironment environment) {
        var section = configuration.GetSection("ConnectedApps");
        if (!section.GetValue<bool>("Enabled")) return null;

        if (!Uri.TryCreate(section["Issuer"], UriKind.Absolute, out var issuer) ||
            issuer is not { Scheme: "https", PathAndQuery: "/", Fragment: "", UserInfo: "" })
            throw new InvalidOperationException("ConnectedApps:Issuer must be a root HTTPS URL.");

        var client = new NativeClient("stepwise-codex", "Codex", new("http://127.0.0.1/callback"));
        var registration = new ConnectedAppsRegistration(issuer, new(issuer, McpFeature.ResourcePath), client,
            GetTokenLifetime(nameof(ConnectedAppsRegistration.AccessTokenLifetime), TimeSpan.FromMinutes(15)),
            GetTokenLifetime(nameof(ConnectedAppsRegistration.RefreshTokenLifetime), MaximumRefreshTokenLifetime));
        services.AddSingleton(registration);
        services.AddScoped<ConnectionGrants>();
        services.AddScoped<ConnectionEndpoints>();
        services.AddHostedService<ConnectionCleanup>();
        services.AddRazorComponents();
        services.AddOpenIddict()
            .AddCore(core => core.UseEntityFrameworkCore()
                .UseDbContext<StepWiseDbContext>()
                .ReplaceDefaultEntities<ConnectedApplication, ConnectionGrant, OpenIddictEntityFrameworkCoreScope<Guid>, ConnectedToken, Guid>())
            .AddServer(server => {
                server.SetIssuer(issuer)
                    .SetConfigurationEndpointUris(new Uri(issuer, "/.well-known/oauth-authorization-server"),
                        new Uri(issuer, "/.well-known/openid-configuration"))
                    .SetJsonWebKeySetEndpointUris(new Uri(issuer, "/.well-known/jwks"))
                    .SetAuthorizationEndpointUris(new Uri(issuer, "/connect/authorize"))
                    .SetTokenEndpointUris(new Uri(issuer, "/connect/token"))
                    .RegisterResources(registration.Resource)
                    .AllowAuthorizationCodeFlow()
                    .AllowRefreshTokenFlow()
                    .SetRefreshTokenLifetime(registration.RefreshTokenLifetime)
                    .SetRefreshTokenReuseLeeway(null)
                    .RequireProofKeyForCodeExchange()
                    .EnableAuthorizationRequestCaching()
                    .SetAccessTokenLifetime(registration.AccessTokenLifetime)
                    .Configure(options => {
                        options.RequestTokenLifetime = TimeSpan.FromMinutes(10);
                        options.CodeChallengeMethods.Remove(CodeChallengeMethods.Plain);
                        options.Scopes.Remove(Scopes.OpenId);
                    });
                server.UseAspNetCore().EnableAuthorizationEndpointPassthrough().EnableTokenEndpointPassthrough();

                // Codex requests advertised scopes automatically; keep offline access an explicit opt-in.
                server.AddEventHandler<HandleConfigurationRequestContext>(handler => handler
                    .SetOrder(OpenIddict.Server.OpenIddictServerHandlers.Discovery.AttachScopes.Descriptor.Order + 1)
                    .UseInlineHandler(context => {
                        context.Scopes.Remove(Scopes.OfflineAccess);
                        return default;
                    }));

                server.AddEventHandler<ValidateAuthorizationRequestContext>(handler =>
                    handler.UseInlineHandler(context => ValidateTarget(context, registration)));
                server.AddEventHandler<ValidateTokenRequestContext>(handler =>
                    handler.UseInlineHandler(context => ValidateTarget(context, registration)));

                if (issuer.IsLoopback && (environment.IsDevelopment() || environment.IsEnvironment("Test")))
                    server.AddDevelopmentSigningCertificate().AddDevelopmentEncryptionCertificate();
                else
                    AddCertificates(server, section);
            });
        return registration;

        TimeSpan GetTokenLifetime(string name, TimeSpan defaultLifetime) {
            if (!environment.IsDevelopment()) return defaultLifetime;

            var lifetime = section.GetValue<TimeSpan?>(name) ?? defaultLifetime;
            if (lifetime < TimeSpan.FromSeconds(1) || lifetime > defaultLifetime ||
                lifetime.Ticks % TimeSpan.TicksPerSecond != 0)
                throw new InvalidOperationException($"ConnectedApps:{name} must be a whole number of seconds between 1 second and {defaultLifetime}.");

            return lifetime;
        }
    }

    private static void AddCertificates(OpenIddictServerBuilder server, IConfigurationSection configuration) {
        var signing = configuration.GetSection("SigningThumbprints").Get<string[]>() ?? [];
        var encryption = configuration.GetSection("EncryptionThumbprints").Get<string[]>() ?? [];
        if (signing.Length == 0 || encryption.Length == 0 || signing.Intersect(encryption, StringComparer.OrdinalIgnoreCase).Any())
            throw new InvalidOperationException("Configure distinct ConnectedApps signing and encryption certificates.");

        foreach (var thumbprint in signing)
            server.AddSigningCertificate(thumbprint);
        foreach (var thumbprint in encryption)
            server.AddEncryptionCertificate(thumbprint);
    }

    private static ValueTask ValidateTarget(BaseValidatingContext context, ConnectedAppsRegistration registration) {
        var request = context.Transaction.Request!;
        if (request.ClientId != registration.Client.Id)
            context.Reject(Errors.UnauthorizedClient);
        else if ((context is ValidateAuthorizationRequestContext || request.IsAuthorizationCodeGrantType()) &&
            string.IsNullOrEmpty(request.RedirectUri))
            context.Reject(Errors.InvalidRequest);
        else if (request.Resources is not [var resource] || resource != registration.Resource.AbsoluteUri ||
            request.HasParameter(Parameters.Audience))
            context.Reject(Errors.InvalidTarget);
        else if (request.Scope is not (null or "" or Scopes.OfflineAccess))
            context.Reject(Errors.InvalidScope);
        return default;
    }

    public static async Task InitializeConnectedAppsAsync(this WebApplication app) {
        if (app.Services.GetService<ConnectedAppsRegistration>() is not { } registration)
            return;

        await using var scope = app.Services.CreateAsyncScope();
        var applications = scope.ServiceProvider.GetRequiredService<OpenIddictApplicationManager<ConnectedApplication>>();
        var client = registration.Client;
        var descriptor = new OpenIddictApplicationDescriptor {
            ApplicationType = ApplicationTypes.Native,
            ClientId = client.Id,
            ClientType = ClientTypes.Public,
            ConsentType = ConsentTypes.Explicit,
            DisplayName = client.Name,
            RedirectUris = { client.Callback },
            Permissions = {
                Permissions.Endpoints.Authorization, Permissions.Endpoints.Token,
                Permissions.GrantTypes.AuthorizationCode, Permissions.GrantTypes.RefreshToken, Permissions.ResponseTypes.Code,
                Permissions.Prefixes.Resource + registration.Resource.AbsoluteUri
            },
            Requirements = { Requirements.Features.ProofKeyForCodeExchange }
        };

        // Serialize replica startup even on first boot, when there is no client row to lock.
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(hashtext('stepwise:connected-apps'))");
        if (await applications.FindByClientIdAsync(client.Id) is { } existing)
            await applications.UpdateAsync(existing, descriptor);
        else
            await applications.CreateAsync(descriptor);
        await transaction.CommitAsync();
    }

    public static void UseConnectedApps(this WebApplication app) {
        var authority = app.Services.GetService<ConnectedAppsRegistration>()?.Issuer.Authority;
        app.Use(async (context, next) => {
            var request = context.Request;
            if (request.Path.StartsWithSegments("/connect") ||
                request.Path.StartsWithSegments("/.well-known/oauth-authorization-server") ||
                request.Path.StartsWithSegments("/.well-known/openid-configuration") ||
                request.Path.StartsWithSegments("/.well-known/jwks")) {
                if (authority is null || !request.IsHttps ||
                    !string.Equals(request.Host.Value, authority, StringComparison.OrdinalIgnoreCase)) {
                    context.Response.StatusCode = StatusCodes.Status404NotFound;
                    return;
                }
                context.Response.Headers.ContentSecurityPolicy = "frame-ancestors 'none'; base-uri 'none'";
                context.Response.Headers["Referrer-Policy"] = "no-referrer";
                context.Response.Headers.CacheControl = "no-store";
            }
            await next(context);
        });
    }

    public static void MapConnectedApps(this IEndpointRouteBuilder app) {
        if (app.ServiceProvider.GetService<ConnectedAppsRegistration>() is null)
            return;

        var group = app.MapGroup("/connect").ExcludeFromDescription();
        group.MapMethods("/authorize", ["GET", "POST"], (HttpContext context, ConnectionEndpoints endpoints) => endpoints.AuthorizeAsync(context));
        group.MapPost("/token", (HttpContext context, ConnectionEndpoints endpoints) => endpoints.ExchangeAsync(context));
        group.MapGet("/apps", (HttpContext context, ConnectionEndpoints endpoints) => endpoints.ListAsync(context));
        group.MapPost("/disconnect", (HttpContext context, ConnectionEndpoints endpoints) => endpoints.DisconnectAsync(context));
    }
}
