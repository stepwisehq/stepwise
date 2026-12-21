using System.Text;
using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using StepWise.AspNetCore.Extensions;
using StepWise.Configuration.Options;
using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.Security;
using StepWise.Server;
using StepWise.Server.Auth;
using StepWise.Server.Security;
using StepWise.Services;

namespace StepWise.Auth;

public static class AuthFeature {
    public static IServiceCollection AddStepWiseAuth(this IServiceCollection services, IConfiguration configuration) {
        services.Configure<AuthOptions>(configuration.GetSection("Auth"));
        services.AddScoped<AuthService>();
        services.AddScoped<DelegationPolicy>();
        services.AddScoped<AuthSetupService>();
        services.AddScoped<IValidator<AuthSetupDto>, AuthSetupDtoValidator>();
        services.AddScoped<DevelopmentUserProvisioner>();
        services.AddScoped<IUserAccessor>(x => x.GetRequiredService<UserAccessor>());
        services.AddScoped<UserAccessor>();
        services.AddScoped(s => s.GetRequiredService<IHttpContextAccessor>().HttpContext!.User);
        services.AddScoped<IValidator<AuthRegisterDto>, AuthRegisterDtoValidator>();
        services.AddAuthorization();
        services.Configure<MvcOptions>(options => {
            var policy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .RequireAssertion(ctx => ctx.User.Identity?.AuthenticationType != "StepWise.Anonymous")
                .Build();
            options.Filters.Add(new AuthorizeFilter(policy));
        });

        AddIdentity(services);
        AddAuthentication(services, configuration);
        ConfigureCookies(services);
        return services;
    }

    private static void AddIdentity(IServiceCollection services) {
        services.AddIdentity<ApplicationUser, IdentityRole<Guid>>(options => {
                options.SignIn.RequireConfirmedAccount = true;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredUniqueChars = 0;
                options.ClaimsIdentity.UserIdClaimType = SWClaimTypes.Id;
                options.ClaimsIdentity.UserNameClaimType = SWClaimTypes.UserName;
                options.ClaimsIdentity.EmailClaimType = SWClaimTypes.Email;
                options.ClaimsIdentity.RoleClaimType = SWClaimTypes.Role;
            })
            .AddEntityFrameworkStores<StepWiseDbContext>()
            .AddDefaultTokenProviders()
            .AddSignInManager();
        services.AddScoped<IUserConfirmation<ApplicationUser>, ApprovedUserConfirmation>();
        services.AddScoped<IUserClaimsPrincipalFactory<ApplicationUser>, SwUserClaimsPrincipalFactory>();
    }

    private static void AddAuthentication(IServiceCollection services, IConfiguration configuration) {
        var authBuilder = services.AddAuthentication()
            .AddJwtBearer()
            .AddCookie("StepWise.Anonymous", options => {
                options.Cookie.Name = "AUTH_ANON";
                options.Events.OnRedirectToAccessDenied = context => {
                        context.Response.StatusCode = 403;
                        return Task.CompletedTask;
                };
                options.Events.OnRedirectToLogin = context => {
                        context.Response.StatusCode = 401;
                        return Task.CompletedTask;
                };
            });

        var googleAuth = configuration.GetSection("Auth").Get<AuthOptions>()?.Google;
        if (googleAuth is not null) {
            authBuilder.AddOAuth<GoogleOptions, StepWiseGoogleHandler>(GoogleDefaults.AuthenticationScheme, "Google", opts => {
                opts.ClientId = googleAuth.ClientId;
                opts.ClientSecret = googleAuth.ClientSecret;
                opts.CallbackPath = "/api/v1/auth/signin-google";
                opts.ClaimActions.MapAll();
            });
        }
    }

    private static void ConfigureCookies(IServiceCollection services) {
        services.ConfigureApplicationCookie(options =>{
            options.Cookie.Name = "AUTH";
            options.ForwardDefaultSelector = ctx =>
                !ctx.Request.Headers["Authorization"].IsNullOrEmpty() ? "Bearer" : null;
            options.Events.OnRedirectToAccessDenied = context => {
                     context.Response.StatusCode = 403;
                     return Task.CompletedTask;
            };

            options.Events.OnCheckSlidingExpiration = context => {
                return Task.CompletedTask;
            };

            options.Events.OnRedirectToLogin = context => {
                    context.Response.StatusCode = 401;
                    return Task.CompletedTask;
            };

            options.Events.OnSignedIn = context => {
                var swAuth = JsonSerializer.Serialize(new {
                    id = context.Principal?.Identity?.Name,
                    org = int.Parse(context.Principal?.Claims?.FirstOrDefault(c => c.Type == "org")?.Value ?? "-1"),
                    name = context.Principal?.Identity?.Name,
                    email = context.Principal?.Identity?.Name,
                    picture = context.Principal?.FindFirst(SWClaimTypes.Picture)?.Value,
                    expiry = context.Properties.ExpiresUtc?.ToUnixTimeSeconds(),
                    anonymous = context.Principal?.HasClaim(System.Security.Claims.ClaimTypes.Anonymous, "true") ?? false,
                });

                context.Response.AppendUnencodedCookie("AUTH_CLIENT", Convert.ToBase64String(Encoding.UTF8.GetBytes(swAuth)), new CookieOptions {
                    Expires = context.Properties.ExpiresUtc,
                    HttpOnly = false,
                    SameSite = SameSiteMode.Strict,
                });
                return Task.CompletedTask;
            };
            options.Events.OnSigningOut = context => {
                context.Response.Cookies.Delete("AUTH_CLIENT");
                return Task.CompletedTask;
            };
        });
    }

    public static ModelBuilder ConfigureAuth(this ModelBuilder builder) {
        builder.Entity<ApplicationUser>().ToTable("users");
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("user_claims");
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("user_logins");
        builder.Entity<IdentityUserToken<Guid>>().ToTable("user_tokens");
        builder.Entity<IdentityUserRole<Guid>>().ToTable("user_role_memberships");
        builder.Entity<IdentityRole<Guid>>().ToTable("user_roles");
        builder.Entity<IdentityRoleClaim<Guid>>().ToTable("user_role_claims");
        return builder;
    }
}
