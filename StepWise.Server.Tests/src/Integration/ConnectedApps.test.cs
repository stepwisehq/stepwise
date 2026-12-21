using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using OpenIddict.Core;
using StepWise.ConnectedApps;
using StepWise.Data.Models;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace StepWise.Server.Tests;

[Collection(ServerIntegrationCollection.Name)]
public class ConnectedAppsTests(ServerIntegrationFixture fixture)
{
    private const string ClientId = "stepwise-codex";
    private const string Resource = "https://localhost/mcp";
    private const string Callback = "http://127.0.0.1:49152/callback";
    private const string Password = "password";

    [Fact]
    public async Task Authorize_LoginDenialAndSwappedForm_DoNotCreateConnections()
    {
        await using var factory = CreateFactory();
        var user = await CreateUser(factory);
        using var browser = CreateBrowser(factory);
        var request = NewRequest();
        var response = await FollowLocalRedirects(browser, request.Url);
        var login = new Uri(browser.BaseAddress!, Assert.IsType<Uri>(response.Headers.Location));
        Assert.Equal("/auth/login", login.AbsolutePath);
        var continuation = QueryHelpers.ParseQuery(login.Query)["returnUrl"].ToString();
        Assert.StartsWith("/connect/authorize", continuation);
        await Login(browser, user.Email!);

        var consent = await ReadForm(await FollowLocalRedirects(browser, continuation));
        Assert.Contains("Codex", consent.Text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(user.Email!, consent.Text);
        Assert.Contains(Resource, consent.Text);
        var denied = await Decide(browser, consent, "deny");
        var deniedQuery = QueryHelpers.ParseQuery(denied.Headers.Location!.Query);
        Assert.Equal("access_denied", deniedQuery["error"]);
        Assert.Equal(request.State, deniedQuery["state"]);
        AssertRejected(await Decide(browser, consent));
        Assert.Empty(await Grants(factory, user.Id));

        var first = await Consent(browser, NewRequest());
        var second = await Consent(browser, NewRequest());
        first.Fields["request_uri"] = second.Fields["request_uri"];
        AssertRejected(await Decide(browser, first));
        Assert.Empty(await Grants(factory, user.Id));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Authorize_SoleMembershipChangesToAnotherOrg_DoesNotRebindApproval(bool hasApproved)
    {
        await using var factory = CreateFactory();
        var user = await CreateUser(factory);
        using var browser = CreateBrowser(factory);
        await Login(browser, user.Email!);
        var request = NewRequest();
        var consent = await Consent(browser, request);
        var approval = hasApproved ? await Decide(browser, consent) : null;
        await SetMemberships(factory, user.Id, fixture.Authorization.OrganizationBId);

        if (approval is null)
        {
            AssertRejected(await Decide(browser, consent));
            Assert.Empty(await Grants(factory, user.Id));
        }
        else
        {
            var exchange = await Exchange(browser, request, Code(approval));
            Assert.Equal(HttpStatusCode.BadRequest, exchange.StatusCode);
            var grant = Assert.Single(await Grants(factory, user.Id));
            Assert.Equal(fixture.Authorization.OrganizationAId, grant.OrgId);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public async Task Authorize_WithoutSoleMembership_DoesNotCreateConnection(int membershipCount)
    {
        await using var factory = CreateFactory();
        var user = await CreateUser(factory);
        await SetMemberships(factory, user.Id, membershipCount == 0
            ? [] : [fixture.Authorization.OrganizationAId, fixture.Authorization.OrganizationBId]);
        using var browser = CreateBrowser(factory);
        await Login(browser, user.Email!);

        AssertRejected(await FollowLocalRedirects(browser, NewRequest().Url));
        Assert.Empty(await Grants(factory, user.Id));
    }

    [Fact]
    public async Task Disconnect_SharedDevicesAndOutstandingCode_RevokesOnlyOwnedGrantAndReapprovalCreatesNewGrant()
    {
        await using var factory = CreateFactory();
        var alice = await CreateUser(factory);
        var bob = await CreateUser(factory);
        using var deviceOne = CreateBrowser(factory);
        using var deviceTwo = CreateBrowser(factory);
        using var otherUser = CreateBrowser(factory);
        await Login(deviceOne, alice.Email!);
        await Login(deviceTwo, alice.Email!);
        await Login(otherUser, bob.Email!);
        await Task.WhenAll(Connect(deviceOne), Connect(deviceTwo));
        var grant = Assert.Single(await Grants(factory, alice.Id));
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
            Assert.Equal(2, await db.Set<ConnectedToken>().CountAsync(token =>
                token.Authorization!.Id == grant.Id && token.Type == TokenTypeIdentifiers.AccessToken));
        }

        var outstanding = NewRequest();
        var outstandingCode = Code(await Decide(deviceOne, await Consent(deviceOne, outstanding)));
        await Connect(otherUser);
        var bobGrant = Assert.Single(await Grants(factory, bob.Id));
        var bobList = await ReadForm(await otherUser.GetAsync("/connect/apps"));
        bobList.Fields["grantId"] = grant.Id.ToString();
        var unauthorized = await otherUser.PostAsync("/connect/disconnect", new FormUrlEncodedContent(bobList.Fields));
        Assert.Equal(HttpStatusCode.Conflict, unauthorized.StatusCode);
        Assert.Equal(Statuses.Valid, (await Grants(factory, alice.Id)).Single().Status);

        await SetMemberships(factory, alice.Id, fixture.Authorization.OrganizationBId);
        await Connect(deviceOne);
        var orgBGrant = (await Grants(factory, alice.Id)).Single(candidate => candidate.OrgId == fixture.Authorization.OrganizationBId);
        await SetMemberships(factory, alice.Id);
        var list = await ReadForm(await deviceOne.GetAsync("/connect/apps"), grant.Id);
        var disconnect = await deviceOne.PostAsync("/connect/disconnect", new FormUrlEncodedContent(list.Fields));
        Assert.Equal(HttpStatusCode.Redirect, disconnect.StatusCode);
        var grants = await Grants(factory, alice.Id);
        Assert.Equal(Statuses.Revoked, grants.Single(candidate => candidate.Id == grant.Id).Status);
        Assert.Equal(Statuses.Valid, grants.Single(candidate => candidate.Id == orgBGrant.Id).Status);
        Assert.Equal(Statuses.Valid, (await Grants(factory, bob.Id)).Single(candidate => candidate.Id == bobGrant.Id).Status);
        await SetMemberships(factory, alice.Id, fixture.Authorization.OrganizationAId);
        Assert.Equal(HttpStatusCode.BadRequest, (await Exchange(deviceTwo, outstanding, outstandingCode)).StatusCode);

        await Connect(deviceTwo);
        var replacement = (await Grants(factory, alice.Id)).Single(candidate =>
            candidate.Status == Statuses.Valid && candidate.OrgId == fixture.Authorization.OrganizationAId);
        Assert.NotEqual(grant.Id, replacement.Id);
    }

    [Fact]
    public async Task Disconnect_LostWrite_DoesNotReportSuccessForStillValidGrant()
    {
        await using var factory = CreateFactory();
        var user = await CreateUser(factory);
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var app = await db.Set<ConnectedApplication>().SingleAsync();
        var grants = scope.ServiceProvider.GetRequiredService<ConnectionGrants>();
        var grantId = await grants.ApproveAsync(app.Id, user.Id, user.OrgId!.Value, default);

        var manager = scope.ServiceProvider.GetRequiredService<OpenIddictAuthorizationManager<ConnectionGrant>>();
        await manager.FindByIdAsync(grantId.ToString());
        await db.Set<ConnectionGrant>().Where(grant => grant.Id == grantId)
            .ExecuteUpdateAsync(update => update.SetProperty(grant => grant.ConcurrencyToken, "changed"));

        Assert.False(await grants.DisconnectAsync(grantId, user.Id, default));
        Assert.Equal(Statuses.Valid, Assert.Single(await Grants(factory, user.Id)).Status);
    }

    [Fact]
    public async Task AccountLocked_RejectsPendingConsentAndOutstandingCode()
    {
        await using var factory = CreateFactory();
        var user = await CreateUser(factory);
        using var browser = CreateBrowser(factory);
        await Login(browser, user.Email!);
        var request = NewRequest();
        var code = Code(await Decide(browser, await Consent(browser, request)));
        var pending = await Consent(browser, NewRequest());

        await using var scope = factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var current = await users.FindByIdAsync(user.Id.ToString());
        Assert.True((await users.SetLockoutEndDateAsync(current!, DateTimeOffset.UtcNow.AddHours(1))).Succeeded);

        AssertRejected(await Decide(browser, pending));
        Assert.Equal(HttpStatusCode.BadRequest, (await Exchange(browser, request, code)).StatusCode);
    }

    [Theory]
    [InlineData("verifier")]
    [InlineData("resource")]
    [InlineData("missing-resource")]
    public async Task Exchange_InvalidBinding_DoesNotIssueAccessToken(string mismatch)
    {
        await using var factory = CreateFactory();
        var user = await CreateUser(factory);
        using var browser = CreateBrowser(factory);
        await Login(browser, user.Email!);
        var request = NewRequest();
        var code = Code(await Decide(browser, await Consent(browser, request)));

        var response = await Exchange(browser, request, code,
            verifier: mismatch == "verifier" ? new string('x', 64) : null,
            resource: mismatch == "resource" ? "https://other.example/mcp" : Resource,
            hasResource: mismatch != "missing-resource");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = JsonNode.Parse(await response.Content.ReadAsStringAsync())!;
        Assert.Null(body["access_token"]);
    }

    private WebApplicationFactory<Program> CreateFactory() => fixture.Factory.WithWebHostBuilder(builder =>
    {
        builder.UseSetting("ConnectedApps:Enabled", "true");
        builder.UseSetting("ConnectedApps:Issuer", "https://localhost/");
    });

    private static HttpClient CreateBrowser(WebApplicationFactory<Program> factory) => factory.CreateClient(new()
    {
        BaseAddress = new("https://localhost"), AllowAutoRedirect = false,
    });

    private async Task<ApplicationUser> CreateUser(WebApplicationFactory<Program> factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var email = $"connected-{Guid.NewGuid():N}@example.com";
        var user = new ApplicationUser {
            UserName = email, Email = email, EmailConfirmed = true, OrgId = fixture.Authorization.OrganizationAId,
            OrgMemberships = [new() { OrgId = fixture.Authorization.OrganizationAId, IsPrimary = true }]
        };
        Assert.True((await users.CreateAsync(user, Password)).Succeeded);
        return user;
    }

    private static async Task Login(HttpClient browser, string email)
    {
        var response = await browser.PostAsJsonAsync("/api/v1/auth/login", new { userName = email, password = Password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(response.Headers.GetValues("Set-Cookie"), cookie => cookie.StartsWith("AUTH="));
    }

    private static async Task SetMemberships(WebApplicationFactory<Program> factory, Guid userId, params int[] orgIds)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        await db.UserOrgMemberships.Where(membership => membership.UserId == userId).ExecuteDeleteAsync();
        db.UserOrgMemberships.AddRange(orgIds.Select(orgId => new UserOrgMembership { UserId = userId, OrgId = orgId, IsPrimary = false }));
        await db.SaveChangesAsync();
    }

    private static async Task<List<ConnectionGrant>> Grants(WebApplicationFactory<Program> factory, Guid userId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<StepWiseDbContext>().Set<ConnectionGrant>()
            .AsNoTracking().Where(grant => grant.Subject == userId.ToString() && grant.Type == AuthorizationTypes.Permanent).ToListAsync();
    }

    private static AuthorizationRequest NewRequest()
    {
        var verifier = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(48));
        var state = Guid.NewGuid().ToString("N");
        return new(QueryHelpers.AddQueryString("/connect/authorize", new Dictionary<string, string?>
        {
            ["client_id"] = ClientId, ["redirect_uri"] = Callback, ["response_type"] = "code",
            ["resource"] = Resource, ["state"] = state,
            ["code_challenge"] = WebEncoders.Base64UrlEncode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier))),
            ["code_challenge_method"] = "S256",
        }), verifier, state);
    }

    private static async Task<HttpResponseMessage> FollowLocalRedirects(HttpClient browser, string url)
    {
        for (var redirects = 0; redirects < 8; redirects++)
        {
            var response = await browser.GetAsync(url);
            if (response.Headers.Location is not { } location)
                return response;
            var target = new Uri(browser.BaseAddress!, location);
            if (target.Host != "localhost" || target.AbsolutePath == "/auth/login")
                return response;
            url = target.PathAndQuery;
        }
        throw new InvalidOperationException("Authorization did not reach consent.");
    }

    private static async Task<ConsentForm> Consent(HttpClient browser, AuthorizationRequest request) =>
        await ReadForm(await FollowLocalRedirects(browser, request.Url));

    private static async Task<ConsentForm> ReadForm(HttpResponseMessage response, Guid? grantId = null)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var document = await new HtmlParser().ParseDocumentAsync(await response.Content.ReadAsStringAsync());
        var form = document.QuerySelectorAll("form").Single(element => grantId is null ||
            element.QuerySelector("input[name=grantId]")?.GetAttribute("value") == grantId.ToString());
        var fields = form.QuerySelectorAll("input[type=hidden][name]").ToDictionary(
            element => element.GetAttribute("name")!, element => element.GetAttribute("value") ?? "");
        return new(fields, document.Body!.TextContent);
    }

    private static Task<HttpResponseMessage> Decide(HttpClient browser, ConsentForm form, string decision = "approve")
    {
        form.Fields["decision"] = decision;
        return browser.PostAsync("/connect/authorize", new FormUrlEncodedContent(form.Fields));
    }

    private static string Code(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var code = QueryHelpers.ParseQuery(response.Headers.Location!.Query)["code"].ToString();
        Assert.False(string.IsNullOrEmpty(code));
        return code;
    }

    private static Task<HttpResponseMessage> Exchange(HttpClient browser, AuthorizationRequest request, string code,
        string? verifier = null, string resource = Resource, bool hasResource = true)
    {
        var fields = new Dictionary<string, string>
        {
            ["grant_type"] = GrantTypes.AuthorizationCode, ["client_id"] = ClientId,
            ["redirect_uri"] = Callback, ["code"] = code, ["code_verifier"] = verifier ?? request.Verifier,
        };
        if (hasResource)
            fields["resource"] = resource;
        return browser.PostAsync("/connect/token", new FormUrlEncodedContent(fields));
    }

    private static async Task Connect(HttpClient browser)
    {
        var request = NewRequest();
        var code = Code(await Decide(browser, await Consent(browser, request)));
        var response = await Exchange(browser, request, code);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var token = JsonNode.Parse(await response.Content.ReadAsStringAsync())!;
        Assert.False(string.IsNullOrEmpty(token["access_token"]?.GetValue<string>()));
        Assert.Null(token["refresh_token"]);
        Assert.InRange(token["expires_in"]!.GetValue<int>(), 1, 900);
    }

    private static void AssertRejected(HttpResponseMessage response)
    {
        if (response.StatusCode == HttpStatusCode.BadRequest)
            return;
        Assert.NotNull(response.Headers.Location);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var query = QueryHelpers.ParseQuery(response.Headers.Location.Query);
        Assert.False(string.IsNullOrEmpty(query["error"]));
        Assert.False(query.ContainsKey("code"));
    }

    private record AuthorizationRequest(string Url, string Verifier, string State);
    private record ConsentForm(Dictionary<string, string> Fields, string Text);
}
