using System.Net;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StepWise.Auth;
using StepWise.Data.Models;
using StepWise.Dto;

namespace StepWise.Server.Tests;

public class FirstRunSetupTests : IAsyncLifetime
{
    private const string Password = "password";
    private AspirePostgres database = null!;

    public async Task InitializeAsync() => database = await AspirePostgres.StartAsync();
    public async Task DisposeAsync()
    {
        if (database is not null) await database.DisposeAsync();
    }

    [Fact]
    public async Task Setup_ConcurrentClaims_CreatesOnePersistentAdminWhoCanLogInAgain()
    {
        await using var factory = new SetupFactory(database.ConnectionString);
        using var first = CreateClient(factory);
        using var second = CreateClient(factory);
        Assert.True((await first.GetFromJsonAsync<AuthInfoDto>("/api/v1/auth"))!.IsSetupRequired);

        var responses = await Task.WhenAll(
            first.PostAsJsonAsync("/api/v1/auth/setup", Setup("first@example.com")),
            second.PostAsJsonAsync("/api/v1/auth/setup", Setup("second@example.com")));

        Assert.True(responses.Any(response => response.StatusCode == HttpStatusCode.OK), string.Join("\n", await Task.WhenAll(responses.Select(async response => $"{response.StatusCode}: {await response.Content.ReadAsStringAsync()}"))));
        var success = Assert.Single(responses, response => response.StatusCode == HttpStatusCode.OK);
        var conflict = Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Conflict);
        Assert.Equal("SetupUnavailable", (await conflict.Content.ReadFromJsonAsync<ErrorDto>())!.Code);
        Assert.True(success.Headers.Contains("Set-Cookie"));
        var admin = (await success.Content.ReadFromJsonAsync<UserDto>())!;
        var winningClient = responses[0] == success ? first : second;
        (await winningClient.PostAsync("/api/v1/auth/logout", null)).EnsureSuccessStatusCode();
        var login = await winningClient.PostAsJsonAsync("/api/v1/auth/login", new { userName = admin.UserName, password = Password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var user = await db.Users.SingleAsync(user => user.IsSysAdmin);
        Assert.Equivalent(new { admin.Id, EmailConfirmed = false, IsAccountApproved = true, OrgId = admin.OrgId }, user);
        Assert.Equivalent(new { UserId = admin.Id, OrgId = admin.OrgId!.Value, IsPrimary = true },
            await db.UserOrgMemberships.SingleAsync());
        Assert.False(await scope.ServiceProvider.GetRequiredService<AuthSetupService>().IsRequiredAsync());
        Assert.False((await second.GetFromJsonAsync<AuthInfoDto>("/api/v1/auth"))!.IsSetupRequired);
        Assert.True((await second.GetFromJsonAsync<AuthInfoDto>("/api/v1/auth"))!.IsRegistrationAllowed);

        using var external = CreateClient(factory);
        external.DefaultRequestHeaders.Add("x-test-external-email", admin.UserName);
        var callback = await external.GetAsync("/api/v1/auth/external-callback");
        Assert.Equal(HttpStatusCode.Redirect, callback.StatusCode);
        Assert.Equal("/auth/register", callback.Headers.Location!.OriginalString);
        Assert.Empty(await scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>().GetLoginsAsync(user));

        var registration = await second.PostAsJsonAsync("/api/v1/auth/registration", new { email = "ordinary@example.com", password = Password });
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);
        var ordinaryLogin = await second.PostAsJsonAsync("/api/v1/auth/login", new { userName = "ordinary@example.com", password = Password });
        Assert.Equal(HttpStatusCode.Unauthorized, ordinaryLogin.StatusCode);
    }

    [Fact]
    public async Task Setup_InvalidOrCrossOriginRequest_LeavesInstallationRetryableAndRegistrationClosed()
    {
        await using var factory = new CustomWebApplicationFactory<Program>(database.ConnectionString);
        using var client = CreateClient(factory);
        var info = (await client.GetFromJsonAsync<AuthInfoDto>("/api/v1/auth"))!;
        Assert.True(info.IsSetupRequired);
        Assert.False(info.IsRegistrationAllowed);
        var registration = await client.PostAsJsonAsync("/api/v1/auth/registration", new { email = "ordinary@example.com", password = Password });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, registration.StatusCode);

        client.DefaultRequestHeaders.Remove("Origin");
        client.DefaultRequestHeaders.Add("Origin", "https://other.example");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/v1/auth/setup", Setup("admin@example.com"))).StatusCode);
        client.DefaultRequestHeaders.Remove("Origin");
        client.DefaultRequestHeaders.Add("Origin", client.BaseAddress!.GetLeftPart(UriPartial.Authority));
        foreach (var body in new[] { "{", "", "null", "{}", """{"email":null,"password":null,"confirmPassword":null}""" })
        {
            using var content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");
            Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync("/api/v1/auth/setup", content)).StatusCode);
        }
        foreach (var dto in new[]
        {
            new { email = "not-an-email", password = Password, confirmPassword = Password },
            new { email = "admin@example.com", password = "short", confirmPassword = "short" },
            new { email = "admin@example.com", password = Password, confirmPassword = "different" },
        })
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, (await client.PostAsJsonAsync("/api/v1/auth/setup", dto)).StatusCode);
        }

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
            Assert.False(await db.UserOrgMemberships.AnyAsync());
            Assert.False(await db.Users.AnyAsync(user => user.Email != null));
            Assert.True(await scope.ServiceProvider.GetRequiredService<AuthSetupService>().IsRequiredAsync());
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            Assert.True((await users.CreateAsync(new() { UserName = "existing@example.com", Email = "existing@example.com", OrgId = null }, Password)).Succeeded);
        }
        Assert.Equal(HttpStatusCode.UnprocessableEntity,
            (await client.PostAsJsonAsync("/api/v1/auth/setup", Setup("existing@example.com"))).StatusCode);
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
            Assert.False(await db.UserOrgMemberships.AnyAsync());
            Assert.False(await db.Users.AnyAsync(user => user.IsSysAdmin || user.IsAccountApproved));
            Assert.True(await scope.ServiceProvider.GetRequiredService<AuthSetupService>().IsRequiredAsync());
        }
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/v1/auth/setup", Setup("admin@example.com"))).StatusCode);
    }

    [Fact]
    public async Task Setup_ExistingNonAdminMembership_ClosesSetup()
    {
        await using var factory = new CustomWebApplicationFactory<Program>(database.ConnectionString);
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
            var organization = await db.Orgs.SingleAsync();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = new ApplicationUser { UserName = "member@example.com", Email = "member@example.com", OrgId = organization.Id };
            user.OrgMemberships.Add(new() { OrgId = organization.Id, IsPrimary = true });
            Assert.True((await users.CreateAsync(user, Password)).Succeeded);
        }
        using var client = CreateClient(factory);
        Assert.False((await client.GetFromJsonAsync<AuthInfoDto>("/api/v1/auth"))!.IsSetupRequired);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/v1/auth/setup", Setup("admin@example.com"))).StatusCode);
    }

    private class SetupFactory(string connectionString) : CustomWebApplicationFactory<Program>(connectionString)
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services =>
            {
                services.AddAuthentication().AddScheme<AuthenticationSchemeOptions, ExternalIdentityHandler>("TestExternal", _ => { });
                services.PostConfigure<CookieAuthenticationOptions>(IdentityConstants.ExternalScheme,
                    options => options.ForwardAuthenticate = "TestExternal");
            });
        }
    }

    private class ExternalIdentityHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var email = Request.Headers["x-test-external-email"].ToString();
            if (email.Length == 0) return Task.FromResult(AuthenticateResult.NoResult());
            var identity = new ClaimsIdentity([
                new Claim(ClaimTypes.NameIdentifier, "unlinked-provider-identity"),
                new Claim("email", email),
            ], "Google");
            var properties = new AuthenticationProperties();
            properties.Items["LoginProvider"] = "Google";
            return Task.FromResult(AuthenticateResult.Success(new(new ClaimsPrincipal(identity), properties, Scheme.Name)));
        }
    }

    private static object Setup(string email) => new { email, password = Password, confirmPassword = Password };

    private static HttpClient CreateClient(CustomWebApplicationFactory<Program> factory)
    {
        var client = factory.CreateClient(new() { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Add("Origin", client.BaseAddress!.GetLeftPart(UriPartial.Authority));
        return client;
    }
}
