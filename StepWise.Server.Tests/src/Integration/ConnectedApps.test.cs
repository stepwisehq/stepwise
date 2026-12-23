using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using OpenIddict.Core;
using OpenIddict.Server;
using OpenIddict.Validation;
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

    [Fact]
    public async Task SoleMembershipChanged_RejectsPendingConsentAndOutstandingCode()
    {
        await using var factory = CreateFactory();
        var user = await CreateUser(factory);
        using var browser = CreateBrowser(factory);
        await Login(browser, user.Email!);
        var request = NewRequest();
        var code = await Approve(browser, request);
        var pending = await Consent(browser, NewRequest());

        await SetMemberships(factory, user.Id, fixture.Authorization.OrganizationBId);

        AssertRejected(await Decide(browser, pending));
        Assert.Equal(HttpStatusCode.BadRequest, (await Exchange(browser, request, code)).StatusCode);
        Assert.Equal(fixture.Authorization.OrganizationAId, Assert.Single(await Grants(factory, user.Id)).OrgId);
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
    public async Task Disconnect_SharedDevicesAndOutstandingCode_RequiresFreshApproval()
    {
        await using var factory = CreateFactory();
        var user = await CreateUser(factory);
        using var deviceOne = CreateBrowser(factory);
        using var deviceTwo = CreateBrowser(factory);
        await Login(deviceOne, user.Email!);
        await Login(deviceTwo, user.Email!);
        using var client = CreateTokenClient(factory);
        var devices = await Task.WhenAll(ConnectOffline(deviceOne, client), ConnectOffline(deviceTwo, client));
        var grant = Assert.Single(await Grants(factory, user.Id));
        Assert.Equal(2, grant.Tokens.Count(token => token.Type == TokenTypeIdentifiers.AccessToken));

        var outstanding = NewRequest();
        var outstandingCode = await Approve(deviceTwo, outstanding);

        await SetMemberships(factory, user.Id);
        var list = await ReadForm(await deviceOne.GetAsync("/connect/apps"));
        var disconnect = await deviceOne.PostAsync("/connect/disconnect", new FormUrlEncodedContent(list.Fields));
        Assert.Equal(HttpStatusCode.Redirect, disconnect.StatusCode);
        Assert.Equal(Statuses.Revoked, Assert.Single(await Grants(factory, user.Id)).Status);

        // Restore membership so only the disconnect can explain the failed exchange.
        await SetMemberships(factory, user.Id, fixture.Authorization.OrganizationAId);
        Assert.Equal(HttpStatusCode.BadRequest, (await Exchange(deviceTwo, outstanding, outstandingCode)).StatusCode);
        await AssertTokenRejected(await Refresh(client, devices[0].RefreshToken));
        await Connect(deviceTwo);
        await AssertTokenRejected(await Refresh(client, devices[1].RefreshToken));
        var replacement = (await Grants(factory, user.Id)).Single(candidate => candidate.Status == Statuses.Valid);
        Assert.NotEqual(grant.Id, replacement.Id);
    }

    [Fact]
    public async Task Disconnect_OnlyOwnerCanRevoke_LeavesOtherConnectionsIntact()
    {
        await using var factory = CreateFactory();
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var app = await db.Set<ConnectedApplication>().SingleAsync(a => a.ClientId == ClientId);
        var grants = scope.ServiceProvider.GetRequiredService<ConnectionGrants>();
        var orgs = fixture.Authorization;
        var alice = orgs.BothOrganizationsUser.Id;
        var bob = orgs.OrganizationAUser.Id;
        var aliceA = await grants.ApproveAsync(app.Id, alice, orgs.OrganizationAId, default);
        var aliceB = await grants.ApproveAsync(app.Id, alice, orgs.OrganizationBId, default);
        var bobA = await grants.ApproveAsync(app.Id, bob, orgs.OrganizationAId, default);

        Assert.False(await grants.DisconnectAsync(aliceA, bob, default));
        Assert.Contains(await grants.ListAsync(alice, default), connection => connection.Id == aliceA);

        Assert.True(await grants.DisconnectAsync(aliceA, alice, default));
        Assert.Equal(aliceB, Assert.Single(await grants.ListAsync(alice, default)).Id);
        Assert.Equal(bobA, Assert.Single(await grants.ListAsync(bob, default)).Id);
    }

    [Fact]
    public async Task Disconnect_LostWrite_DoesNotReportSuccessForStillValidGrant()
    {
        await using var factory = CreateFactory();
        var user = await CreateUser(factory);
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var app = await db.Set<ConnectedApplication>().SingleAsync(a => a.ClientId == ClientId);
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
        var code = await Approve(browser, request);
        var pending = await Consent(browser, NewRequest());

        await using var scope = factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var current = await users.FindByIdAsync(user.Id.ToString());
        Assert.True((await users.SetLockoutEndDateAsync(current!, DateTimeOffset.UtcNow.AddHours(1))).Succeeded);

        AssertRejected(await Decide(browser, pending));
        Assert.Equal(HttpStatusCode.BadRequest, (await Exchange(browser, request, code)).StatusCode);
    }

    [Theory]
    [InlineData(Resource, "wrong-verifier-with-a-valid-length-for-pkce")]
    [InlineData("https://other.example/mcp", null)]
    [InlineData(null, null)]
    public async Task Exchange_InvalidBinding_DoesNotIssueAccessToken(string? resource, string? verifier)
    {
        await using var factory = CreateFactory();
        var user = await CreateUser(factory);
        using var browser = CreateBrowser(factory);
        await Login(browser, user.Email!);
        var request = NewRequest();
        var code = await Approve(browser, request);

        var response = await Exchange(browser, request, code, resource, verifier);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = JsonNode.Parse(await response.Content.ReadAsStringAsync())!;
        Assert.Null(body["access_token"]);
    }

    [Fact]
    public async Task Discovery_DoesNotOptClientsIntoOfflineAccess_ExplicitApprovalStillIssuesRefreshToken()
    {
        await using var factory = CreateFactory();
        var user = await CreateUser(factory);
        using var browser = CreateBrowser(factory);
        using var client = CreateTokenClient(factory);
        var discovery = await client.GetFromJsonAsync<JsonObject>("/.well-known/oauth-authorization-server");
        Assert.NotNull(discovery);
        Assert.DoesNotContain(discovery["scopes_supported"]?.AsArray() ?? [],
            scope => scope?.GetValue<string>() == Scopes.OfflineAccess);
        await Login(browser, user.Email!);
        var request = NewRequest(Scopes.OfflineAccess);
        var consent = await Consent(browser, request);
        Assert.Contains("another 30 days to renew", consent.Text);
        Assert.Contains("stop access and renewal on all devices", consent.Text);
        var code = await Approve(browser, consent);
        var tokens = await ReadTokens(await Exchange(client, request, code));
        await ReadTokens(await Refresh(client, tokens.RefreshToken));
        await Connect(browser);
        Assert.Single(await Grants(factory, user.Id));
    }

    [Theory]
    [InlineData("resource", "https://other.example/mcp")]
    [InlineData("resource", null)]
    [InlineData("scope", "offline_access openid")]
    [InlineData("client_id", "other-client")]
    public async Task Refresh_InvalidBindingOrScopeExpansion_DoesNotIssueTokens(string field, string? value)
    {
        await using var factory = CreateFactory();
        var user = await CreateUser(factory);
        using var browser = CreateBrowser(factory);
        using var client = CreateTokenClient(factory);
        await Login(browser, user.Email!);
        var tokens = await ConnectOffline(browser, client);

        await AssertTokenRejected(await Refresh(client, tokens.RefreshToken, field, value),
            field == "client_id" ? HttpStatusCode.Unauthorized : HttpStatusCode.BadRequest);
        await ReadTokens(await Refresh(client, tokens.RefreshToken));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Refresh_CurrentMembershipAndAccountEligibility_AreRequired(bool isLocked)
    {
        await using var factory = CreateFactory();
        var user = await CreateUser(factory);
        using var browser = CreateBrowser(factory);
        using var client = CreateTokenClient(factory);
        await Login(browser, user.Email!);
        var tokens = await ConnectOffline(browser, client);
        await SetMemberships(factory, user.Id, fixture.Authorization.OrganizationAId, fixture.Authorization.OrganizationBId);
        tokens = await ReadTokens(await Refresh(client, tokens.RefreshToken));
        if (isLocked)
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            Assert.True((await users.SetLockoutEndDateAsync((await users.FindByIdAsync(user.Id.ToString()))!,
                DateTimeOffset.UtcNow.AddHours(1))).Succeeded);
        }
        else
        {
            await SetMemberships(factory, user.Id, fixture.Authorization.OrganizationBId);
        }

        await AssertTokenRejected(await Refresh(client, tokens.RefreshToken));
        Assert.Equal(Statuses.Valid, Assert.Single(await Grants(factory, user.Id)).Status);
    }

    [Fact]
    public async Task Refresh_PerDeviceSlidingWindow_ExpiresIdleDevicesWithoutAbsoluteCap()
    {
        var clock = new ConnectionClock();
        await using var factory = CreateFactory(clock);
        var user = await CreateUser(factory);
        using var browser = CreateBrowser(factory);
        using var client = CreateTokenClient(factory);
        await Login(browser, user.Email!);
        var deviceA = await ConnectOffline(browser, client);
        var deviceB = await ConnectOffline(browser, client);
        var originalGrant = Assert.Single(await Grants(factory, user.Id));
        var originalRefreshTokenIds = originalGrant.Tokens
            .Where(token => token.Type == TokenTypeIdentifiers.RefreshToken).Select(token => token.Id).ToHashSet();
        Assert.Equal(2, originalRefreshTokenIds.Count);

        clock.AdvanceDays(29);
        deviceA = await ReadTokens(await Refresh(client, deviceA.RefreshToken));
        clock.AdvanceDays(2);
        deviceA = await ReadTokens(await Refresh(client, deviceA.RefreshToken));
        await AssertTokenRejected(await Refresh(client, deviceB.RefreshToken));
        await using (var scope = factory.Services.CreateAsyncScope())
            await ConnectionCleanup.PruneAsync(scope.ServiceProvider, clock.GetUtcNow(), default);
        var retainedGrant = Assert.Single(await Grants(factory, user.Id));
        Assert.Equal(originalGrant.Id, retainedGrant.Id);
        Assert.Equal(Statuses.Valid, retainedGrant.Status);
        Assert.DoesNotContain(retainedGrant.Tokens, token => originalRefreshTokenIds.Contains(token.Id));
        deviceA = await ReadTokens(await Refresh(client, deviceA.RefreshToken));
        clock.AdvanceDays(31);
        await AssertTokenRejected(await Refresh(client, deviceA.RefreshToken));
        await Login(browser, user.Email!);
        await ConnectOffline(browser, client);
        await AssertTokenRejected(await Refresh(client, deviceA.RefreshToken));
    }

    [Fact]
    public async Task Refresh_ReplayAfterCleanup_RevokesSiblingDevicesButNotOtherGrants()
    {
        var clock = new ConnectionClock();
        await using var factory = CreateFactory(clock, isMcpEnabled: true);
        var user = await CreateUser(factory);
        var otherUser = await CreateUser(factory);
        using var browser = CreateBrowser(factory);
        using var otherBrowser = CreateBrowser(factory);
        using var client = CreateTokenClient(factory);
        await Login(browser, user.Email!);
        await Login(otherBrowser, otherUser.Email!);
        var redeemed = await ConnectOffline(browser, client);
        var sibling = await ConnectOffline(browser, client);
        clock.AdvanceDays(29);
        var replacement = await ReadTokens(await Refresh(client, redeemed.RefreshToken));
        await using (var scope = factory.Services.CreateAsyncScope())
            await ConnectionCleanup.PruneAsync(scope.ServiceProvider, clock.GetUtcNow(), default);
        var concurrent = await Task.WhenAll(Refresh(client, sibling.RefreshToken), Refresh(client, replacement.RefreshToken));
        sibling = await ReadTokens(concurrent[0]);
        replacement = await ReadTokens(concurrent[1]);
        var other = await ConnectOffline(otherBrowser, client);
        await AssertMcpAdmission(client, sibling.AccessToken, HttpStatusCode.MethodNotAllowed);
        await AssertTokenRejected(await Refresh(client, redeemed.RefreshToken));
        Assert.Equal(Statuses.Revoked, Assert.Single(await Grants(factory, user.Id)).Status);
        await AssertMcpAdmission(client, sibling.AccessToken, HttpStatusCode.Unauthorized);
        await AssertTokenRejected(await Refresh(client, sibling.RefreshToken));
        await AssertTokenRejected(await Refresh(client, replacement.RefreshToken));
        await AssertMcpAdmission(client, other.AccessToken, HttpStatusCode.MethodNotAllowed);
        await ReadTokens(await Refresh(client, other.RefreshToken));
    }

    private static HttpClient CreateTokenClient(WebApplicationFactory<Program> factory) => factory.CreateClient(new()
    {
        BaseAddress = new("https://localhost"), AllowAutoRedirect = false, HandleCookies = false,
    });

    private static async Task<TokenPair> ConnectOffline(HttpClient browser, HttpClient client)
    {
        var request = NewRequest(Scopes.OfflineAccess);
        return await ReadTokens(await Exchange(client, request, await Approve(browser, request)));
    }

    private static async Task<TokenPair> ReadTokens(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = JsonNode.Parse(await response.Content.ReadAsStringAsync())!;
        var accessToken = body["access_token"]?.GetValue<string>();
        Assert.False(string.IsNullOrEmpty(accessToken));
        var refreshToken = body["refresh_token"]?.GetValue<string>();
        Assert.False(string.IsNullOrEmpty(refreshToken));
        return new(accessToken, refreshToken);
    }

    private static Task<HttpResponseMessage> Refresh(HttpClient client, string refreshToken,
        string? field = null, string? value = null)
    {
        var fields = new Dictionary<string, string>
        {
            ["grant_type"] = GrantTypes.RefreshToken, ["client_id"] = ClientId,
            ["refresh_token"] = refreshToken, ["resource"] = Resource,
        };
        if (field is not null)
        {
            if (value is null) fields.Remove(field);
            else fields[field] = value;
        }
        return client.PostAsync("/connect/token", new FormUrlEncodedContent(fields));
    }

    private static async Task AssertTokenRejected(HttpResponseMessage response, HttpStatusCode status = HttpStatusCode.BadRequest)
    {
        Assert.Equal(status, response.StatusCode);
        var body = JsonNode.Parse(await response.Content.ReadAsStringAsync())!;
        Assert.True(body["access_token"] is null);
        Assert.True(body["refresh_token"] is null);
    }

    private static async Task AssertMcpAdmission(HttpClient client, string accessToken, HttpStatusCode status)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/mcp");
        request.Headers.Authorization = new("Bearer", accessToken);
        using var response = await client.SendAsync(request);
        Assert.Equal(status, response.StatusCode);
    }

    private record TokenPair(string AccessToken, string RefreshToken)
    {
        public override string ToString() => nameof(TokenPair);
    }

    private class ConnectionClock : TimeProvider
    {
        private DateTimeOffset now = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => now;
        public void AdvanceDays(int days) => now = now.AddDays(days);
    }

    private WebApplicationFactory<Program> CreateFactory(TimeProvider? clock = null, bool isMcpEnabled = false) => fixture.Factory.WithWebHostBuilder(builder =>
    {
        builder.UseSetting("ConnectedApps:Enabled", "true");
        builder.UseSetting("ConnectedApps:Issuer", "https://localhost/");
        builder.UseSetting("Mcp:Enabled", isMcpEnabled.ToString());
        if (clock is not null)
        {
            builder.ConfigureTestServices(services =>
            {
                services.PostConfigure<OpenIddictServerOptions>(options => options.TimeProvider = clock);
                services.PostConfigure<OpenIddictCoreOptions>(options => options.TimeProvider = clock);
                services.PostConfigure<OpenIddictValidationOptions>(options => options.TimeProvider = clock);
            });
        }
    });

    internal static HttpClient CreateBrowser(WebApplicationFactory<Program> factory) => factory.CreateClient(new()
    {
        BaseAddress = new("https://localhost"), AllowAutoRedirect = false,
    });

    private Task<ApplicationUser> CreateUser(WebApplicationFactory<Program> factory) =>
        CreateUser(factory, fixture.Authorization.OrganizationAId);

    internal static async Task<ApplicationUser> CreateUser(WebApplicationFactory<Program> factory, int orgId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var email = $"connected-{Guid.NewGuid():N}@example.com";
        var user = new ApplicationUser {
            UserName = email, Email = email, EmailConfirmed = true, OrgId = orgId,
            OrgMemberships = [new() { OrgId = orgId, IsPrimary = true }]
        };
        Assert.True((await users.CreateAsync(user, Password)).Succeeded);
        return user;
    }

    internal static async Task Login(HttpClient browser, string email)
    {
        var response = await browser.PostAsJsonAsync("/api/v1/auth/login", new { userName = email, password = Password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(response.Headers.GetValues("Set-Cookie"), cookie => cookie.StartsWith("AUTH="));
    }

    internal static async Task SetMemberships(WebApplicationFactory<Program> factory, Guid userId, params int[] orgIds)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        await db.UserOrgMemberships.Where(membership => membership.UserId == userId).ExecuteDeleteAsync();
        db.UserOrgMemberships.AddRange(orgIds.Select(orgId => new UserOrgMembership { UserId = userId, OrgId = orgId, IsPrimary = false }));
        await db.SaveChangesAsync();
    }

    internal static async Task<List<ConnectionGrant>> Grants(WebApplicationFactory<Program> factory, Guid userId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<StepWiseDbContext>().Set<ConnectionGrant>()
            .AsNoTracking().Include(grant => grant.Tokens)
            .Where(grant => grant.Subject == userId.ToString() && grant.Type == AuthorizationTypes.Permanent).ToListAsync();
    }

    private static AuthorizationRequest NewRequest(string? scope = null)
    {
        var verifier = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(48));
        var state = Guid.NewGuid().ToString("N");
        return new(QueryHelpers.AddQueryString("/connect/authorize", new Dictionary<string, string?>
        {
            ["client_id"] = ClientId, ["redirect_uri"] = Callback, ["response_type"] = "code",
            ["resource"] = Resource, ["state"] = state, ["scope"] = scope,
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

    private static async Task<ConsentForm> ReadForm(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var document = await new HtmlParser().ParseDocumentAsync(await response.Content.ReadAsStringAsync());
        var form = Assert.Single(document.QuerySelectorAll("form"));
        var fields = form.QuerySelectorAll("input[type=hidden][name]").ToDictionary(
            element => element.GetAttribute("name")!, element => element.GetAttribute("value") ?? "");
        return new(fields, document.Body!.TextContent);
    }

    private static Task<HttpResponseMessage> Decide(HttpClient browser, ConsentForm form, string decision = "approve")
    {
        form.Fields["decision"] = decision;
        return browser.PostAsync("/connect/authorize", new FormUrlEncodedContent(form.Fields));
    }

    private static async Task<string> Approve(HttpClient browser, AuthorizationRequest request) =>
        await Approve(browser, await Consent(browser, request));

    private static async Task<string> Approve(HttpClient browser, ConsentForm consent)
    {
        var response = await Decide(browser, consent);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var code = QueryHelpers.ParseQuery(response.Headers.Location!.Query)["code"].ToString();
        Assert.False(string.IsNullOrEmpty(code));
        return code;
    }

    private static Task<HttpResponseMessage> Exchange(HttpClient browser, AuthorizationRequest request, string code,
        string? resource = Resource, string? verifier = null)
    {
        var fields = new Dictionary<string, string>
        {
            ["grant_type"] = GrantTypes.AuthorizationCode, ["client_id"] = ClientId,
            ["redirect_uri"] = Callback, ["code"] = code, ["code_verifier"] = verifier ?? request.Verifier,
        };
        if (resource is not null)
            fields["resource"] = resource;
        return browser.PostAsync("/connect/token", new FormUrlEncodedContent(fields));
    }

    internal static async Task<string> Connect(HttpClient browser)
    {
        var request = NewRequest();
        var code = await Approve(browser, request);
        var response = await Exchange(browser, request, code);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var token = JsonNode.Parse(await response.Content.ReadAsStringAsync())!;
        Assert.False(string.IsNullOrEmpty(token["access_token"]?.GetValue<string>()));
        Assert.Null(token["refresh_token"]);
        Assert.InRange(token["expires_in"]!.GetValue<int>(), 1, 900);
        return token["access_token"]!.GetValue<string>();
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
