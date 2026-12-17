using System.Net;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.WebUtilities;
using StepWise.Data.Models;
using StepWise.Dto;

namespace StepWise.Server.Tests;

[Collection(ServerIntegrationCollection.Name)]
public class GoogleLoginTests(ServerIntegrationFixture fixture)
{
    [Fact]
    public async Task GoogleLogin_ChallengeAndCallback_ResumeOnlyLocalDestinations()
    {
        const string email = "google-login@example.com";
        await using var factory = fixture.Factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Auth:Google:ClientId", "test-client");
            builder.UseSetting("Auth:Google:ClientSecret", "test-secret");
            builder.ConfigureTestServices(services => services.Configure<GoogleOptions>("Google",
                options => options.BackchannelHttpHandler = new GoogleBackchannel(email)));
        });
        await using var scope = factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.True((await users.CreateAsync(new() { UserName = email, Email = email, EmailConfirmed = true, OrgId = null })).Succeeded);

        using var client = factory.CreateClient(new() { BaseAddress = new("https://localhost"), AllowAutoRedirect = false });
        var auth = await client.GetFromJsonAsync<AuthInfoDto>("/api/v1/auth");
        var entry = auth!.Methods.Single(method => method.Provider == "Google").Entry!;

        async Task<Uri> StartLogin(string returnUrl)
        {
            var challenge = await client.PostAsync(QueryHelpers.AddQueryString(entry, "returnUrl", returnUrl), null);
            var query = QueryHelpers.ParseQuery(challenge.Headers.Location!.Query);
            var signIn = await client.GetAsync(QueryHelpers.AddQueryString(query["redirect_uri"]!, new Dictionary<string, string?>
            {
                ["state"] = query["state"],
                ["code"] = "test",
            }));
            return new(client.BaseAddress!, signIn.Headers.Location!);
        }

        const string local = "/api/v1/auth?tag=a%2Bb&tag=c#section";
        var callback = await StartLogin(local);
        var login = await client.GetAsync(callback);
        Assert.Equal(local, login.Headers.Location!.OriginalString);
        Assert.Contains(login.Headers.GetValues("Set-Cookie"), cookie => cookie.StartsWith("AUTH="));

        var loginUrl = QueryHelpers.AddQueryString("/auth/login", "returnUrl", local);
        var expired = await client.GetAsync(callback);
        Assert.Equal(loginUrl, expired.Headers.Location!.OriginalString);

        var sanitized = await StartLogin("https://other.example/");
        Assert.Equal("/", QueryHelpers.ParseQuery(sanitized.Query)["returnUrl"]);
        var tampered = await client.GetAsync(sanitized.AbsolutePath + "?returnUrl=//other.example/");
        Assert.Equal("/", tampered.Headers.Location!.OriginalString);

        (await client.PostAsync("/api/v1/auth/logout", null)).EnsureSuccessStatusCode();
        await using var lockoutScope = factory.Services.CreateAsyncScope();
        var accounts = lockoutScope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var linked = await accounts.FindByEmailAsync(email);
        Assert.True((await accounts.SetLockoutEndDateAsync(linked!, DateTimeOffset.UtcNow.AddHours(1))).Succeeded);
        var lockedOut = await client.GetAsync(await StartLogin(local));
        Assert.Equal(loginUrl, lockedOut.Headers.Location!.OriginalString);
    }

    private class GoogleBackchannel(string email) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = request.Method == HttpMethod.Post
                    ? JsonContent.Create(new { access_token = "test", token_type = "Bearer" })
                    : JsonContent.Create(new { sub = "test-user", email }),
            });
    }
}
