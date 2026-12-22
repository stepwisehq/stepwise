using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using OpenIddict.Abstractions;
using OpenIddict.Core;
using OpenIddict.Server;
using StepWise.ConnectedApps;
using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.Pages.Mcp;
using static StepWise.Server.Tests.ConnectedAppsTests;

namespace StepWise.Server.Tests;

[Collection(ServerIntegrationCollection.Name)]
public class McpPageSearchTests(ServerIntegrationFixture fixture) {
    [Fact]
    public async Task SearchPages_HttpClient_ReturnsPagesAndRunbooksInGrantedOrganization() {
        var auth = fixture.Authorization;
        var query = $"mcp{Guid.NewGuid():N}";
        var page = await CreateSearchablePageAsync(auth.OrganizationAId, auth.OrganizationAUser, query + " guide", false);
        var runbook = await CreateSearchablePageAsync(auth.OrganizationAId, auth.OrganizationAUser, query + " runbook", true);
        var otherPage = await CreateSearchablePageAsync(auth.OrganizationBId, auth.OrganizationBUser, query + " other organization", false);
        await PublishAsync(otherPage, auth.OrganizationBUser, "Other organization instructions");
        foreach (var item in new[] { page, runbook })
            await PublishAsync(item, auth.OrganizationAUser, query + " & restart service.");
        await using var factory = CreateFactory();
        var user = await CreateUser(factory, auth.OrganizationAId);
        var token = await IssueToken(factory, user);
        await SetMemberships(factory, user.Id, auth.OrganizationAId, auth.OrganizationBId);

        var otherUser = await CreateUser(factory, auth.OrganizationBId);
        using var http = CreateBrowser(factory);
        await Login(http, otherUser.Email!);
        http.DefaultRequestHeaders.Authorization = new("Bearer", token);
        http.DefaultRequestHeaders.Add("x-sw-org-id", auth.OrganizationBId.ToString());
        await using var client = await ConnectAsync(http);

        var tool = Assert.Single(await client.ListToolsAsync(), tool => tool.Name == "search_pages");
        Assert.True(tool.ProtocolTool.Annotations?.ReadOnlyHint);
        Assert.NotNull(tool.ProtocolTool.OutputSchema);
        Assert.Equal(["query"], tool.ProtocolTool.InputSchema.GetProperty("required").EnumerateArray().Select(value => value.GetString()));
        Assert.Equal(["query"], tool.ProtocolTool.InputSchema.GetProperty("properties").EnumerateObject().Select(value => value.Name));

        var actual = await client.CallToolAsync("search_pages", new Dictionary<string, object?> { ["query"] = "  " + query + "  " });
        Assert.False(actual.IsError is true);
        var results = JsonNode.Parse(actual.StructuredContent!.Value.GetRawText())!["results"]!.AsArray();
        var expected = new[] { page, runbook }.Select(item => JsonSerializer.SerializeToNode(new {
            id = item.Id, name = item.Name, excerpt = query + " & restart service.",
            url = $"https://ui.example/stepwise/{item.OrgId}/{item.WorkspaceId}/{item.Id}", isRunbook = item.IsRunbook,
        })).ToArray();
        Assert.Equal(2, results.Count);
        Assert.All(expected, item => Assert.Contains(results, result => JsonNode.DeepEquals(item, result)));

        var forbiddenPage = await client.CallToolAsync("get_page", new Dictionary<string, object?> { ["pageId"] = otherPage.Id });
        Assert.True(forbiddenPage.IsError);
        Assert.Null(forbiddenPage.StructuredContent);
        Assert.DoesNotContain("Other organization instructions", JsonSerializer.Serialize(forbiddenPage));

        var empty = await client.CallToolAsync("search_pages", new Dictionary<string, object?> { ["query"] = $"missing{Guid.NewGuid():N}" });
        Assert.False(empty.IsError is true);
        Assert.True(JsonNode.DeepEquals(JsonSerializer.SerializeToNode(new { results = Array.Empty<object>() }),
            JsonNode.Parse(empty.StructuredContent!.Value.GetRawText())));
        var blank = await client.CallToolAsync("search_pages", new Dictionary<string, object?> { ["query"] = " \n " });
        Assert.True(blank.IsError);
        Assert.Contains("Provide search text", Assert.IsType<TextContentBlock>(Assert.Single(blank.Content)).Text);
    }

    [Fact]
    public async Task SearchPages_MembershipRemovedBetweenRequests_DeniesAccessDespiteIncomingClaims() {
        var auth = fixture.Authorization;
        await using var factory = CreateFactory();
        var user = await CreateUser(factory, auth.OrganizationAId);
        using var http = CreateClient(factory, await IssueToken(factory, user));
        await using var client = await ConnectAsync(http);
        var arguments = new Dictionary<string, object?> { ["query"] = "membership" };
        Assert.False((await client.CallToolAsync("search_pages", arguments)).IsError is true);

        await SetMemberships(factory, user.Id, auth.OrganizationBId);
        var failure = await Assert.ThrowsAsync<HttpRequestException>(() => client.CallToolAsync("search_pages", arguments).AsTask());
        Assert.Equal(HttpStatusCode.Forbidden, failure.StatusCode);
    }

    [Fact]
    public async Task GetPage_DraftEditedThenRepublished_ReturnsCurrentPublicationContentAndRevision() {
        var auth = fixture.Authorization;
        var query = $"read{Guid.NewGuid():N}";
        var page = await CreateSearchablePageAsync(auth.OrganizationAId, auth.OrganizationAUser, query, true);
        var firstPublication = await PublishAsync(page, auth.OrganizationAUser, "Published instructions");
        await AddDraftAsync(page, "New draft instructions");
        await using var factory = CreateFactory();
        var user = await CreateUser(factory, auth.OrganizationAId);
        using var http = CreateClient(factory, await IssueToken(factory, user));
        await using var client = await ConnectAsync(http);
        var tool = Assert.Single(await client.ListToolsAsync(), tool => tool.Name == "get_page");
        Assert.True(tool.ProtocolTool.Annotations?.ReadOnlyHint);

        var search = await client.CallToolAsync("search_pages", new Dictionary<string, object?> { ["query"] = query });
        var returnedId = search.StructuredContent!.Value.GetProperty("results")[0].GetProperty("id").GetGuid();
        Assert.Equal(page.Id, returnedId);
        var arguments = new Dictionary<string, object?> { ["pageId"] = returnedId };
        var first = await ReadPageAsync(client, arguments);
        Assert.Contains("Published instructions", first.Content);
        Assert.DoesNotContain("New draft instructions", first.Content);
        AssertPublication(firstPublication, first.Publication);

        var secondPublication = await PublishAsync(page, auth.OrganizationAUser);
        var second = await ReadPageAsync(client, arguments);
        Assert.Contains("New draft instructions", second.Content);
        Assert.DoesNotContain("Published instructions", second.Content);
        AssertPublication(secondPublication, second.Publication);
        Assert.NotEqual(first.Publication.Id, second.Publication.Id);
        Assert.True(second.Publication.Doc.Version > first.Publication.Doc.Version);
        Assert.True(second.Publication.WorkflowRef!.Revision > first.Publication.WorkflowRef!.Revision);
    }

    [Fact]
    public async Task GetPage_UnpublishedPage_ReturnsClearErrorWithoutDraftContent() {
        var auth = fixture.Authorization;
        var page = await CreateSearchablePageAsync(auth.OrganizationAId, auth.OrganizationAUser, "Unpublished guide", false);
        await AddDraftAsync(page, "Private draft instructions");
        await using var factory = CreateFactory();
        var user = await CreateUser(factory, auth.OrganizationAId);
        using var http = CreateClient(factory, await IssueToken(factory, user));
        await using var client = await ConnectAsync(http);

        var result = await client.CallToolAsync("get_page", new Dictionary<string, object?> { ["pageId"] = page.Id });

        Assert.True(result.IsError);
        Assert.Null(result.StructuredContent);
        var error = Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text;
        Assert.Contains("has not been published", error);
        Assert.DoesNotContain("Private draft instructions", error);
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("POST")]
    [InlineData("DELETE")]
    public async Task Mcp_Disabled_Returns404(string method) {
        using var http = fixture.Factory.CreateClient();
        var response = await http.SendAsync(new(new HttpMethod(method), "/mcp"));
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.DoesNotContain("text/html", response.Content.Headers.ContentType?.ToString() ?? "");
    }

    [Fact]
    public async Task Mcp_OnlyAcceptsHeaderAccessTokens_AdvertisesDiscovery() {
        await using var factory = CreateFactory();
        var user = await CreateUser(factory, fixture.Authorization.OrganizationAId);
        var token = await IssueToken(factory, user);
        using var browser = CreateBrowser(factory);
        var metadata = await browser.GetFromJsonAsync<JsonObject>("/.well-known/oauth-protected-resource/mcp");
        Assert.Equal("https://localhost/mcp", metadata!["resource"]!.GetValue<string>());
        Assert.Equal("https://localhost/", Assert.Single(metadata["authorization_servers"]!.AsArray())!.GetValue<string>());
        Assert.Equal("header", Assert.Single(metadata["bearer_methods_supported"]!.AsArray())!.GetValue<string>());

        await AssertChallenge(browser, method: HttpMethod.Get);
        await AssertChallenge(browser, method: HttpMethod.Delete);
        await AssertChallenge(browser);
        await AssertChallenge(browser, "/mcp?access_token=" + Uri.EscapeDataString(token));
        await Login(browser, user.Email!);
        await AssertChallenge(browser);
        browser.DefaultRequestHeaders.Authorization = new("Bearer", "invalid");
        await AssertChallenge(browser);
        using var testIdentity = CreateBrowser(factory);
        testIdentity.DefaultRequestHeaders.Add(AuthorizationTestAuthenticationHandler.UserIdHeader, user.Id.ToString());
        await AssertChallenge(testIdentity);

        using var connected = CreateClient(factory, token);
        var api = await connected.GetAsync($"/api/v1/orgs/{fixture.Authorization.OrganizationAId}/pages");
        Assert.Equal(HttpStatusCode.Unauthorized, api.StatusCode);
        connected.DefaultRequestHeaders.Add("Origin", "https://untrusted.example");
        Assert.Equal(HttpStatusCode.Forbidden, (await connected.PostAsync("/mcp", null)).StatusCode);
    }

    [Theory]
    [InlineData("https://localhost/other-resource")]
    [InlineData("https://localhost/mcp", "https://localhost/other-resource")]
    public async Task Mcp_WrongOrAdditionalAudience_RejectsOtherwiseValidIssuedToken(params string[] audiences) {
        await using var factory = CreateFactory().WithWebHostBuilder(builder => builder.ConfigureServices(services => {
            services.AddOpenIddict().AddServer().AddEventHandler<OpenIddictServerEvents.ProcessSignInContext>(handler =>
                handler.SetOrder(OpenIddictServerHandlers.PrepareAccessTokenPrincipal.Descriptor.Order + 1)
                    .UseInlineHandler(context => {
                        context.AccessTokenPrincipal?.SetAudiences(audiences);
                        return default;
                    }));
        }));
        var user = await CreateUser(factory, fixture.Authorization.OrganizationAId);
        using var http = CreateClient(factory, await IssueToken(factory, user));
        await AssertChallenge(http);
    }

    [Fact]
    public async Task Mcp_AccountLockedBetweenRequests_RejectsUnexpiredToken() {
        await using var factory = CreateFactory();
        var user = await CreateUser(factory, fixture.Authorization.OrganizationAId);
        using var http = CreateClient(factory, await IssueToken(factory, user));
        await using var client = await ConnectAsync(http);
        await client.ListToolsAsync();

        await using var scope = factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var current = await users.FindByIdAsync(user.Id.ToString());
        Assert.True((await users.SetLockoutEndDateAsync(current!, DateTimeOffset.UtcNow.AddHours(1))).Succeeded);
        Assert.Equal(HttpStatusCode.Forbidden, (await http.PostAsync("/mcp", null)).StatusCode);
    }

    [Fact]
    public async Task Mcp_RevokedToken_DeniedWhileGrantIsStillValid() {
        await using var factory = CreateFactory();
        var user = await CreateUser(factory, fixture.Authorization.OrganizationAId);
        using var http = CreateClient(factory, await IssueToken(factory, user));
        await using var client = await ConnectAsync(http);

        var grant = Assert.Single(await Grants(factory, user.Id));
        await using var scope = factory.Services.CreateAsyncScope();
        var tokens = scope.ServiceProvider.GetRequiredService<OpenIddictTokenManager<ConnectedToken>>();
        await tokens.RevokeByAuthorizationIdAsync(grant.Id.ToString());
        await AssertChallenge(http);
    }

    [Fact]
    public async Task Mcp_DisconnectBothDevices_PersistsAcrossRestartWithoutRevokingSiblingGrants() {
        var auth = fixture.Authorization;
        string aliceAOne, aliceATwo, aliceB, bobA;
        await using (var factory = CreateFactory()) {
            var alice = await CreateUser(factory, auth.OrganizationAId);
            var bob = await CreateUser(factory, auth.OrganizationAId);
            aliceAOne = await IssueToken(factory, alice);
            aliceATwo = await IssueToken(factory, alice);
            var grant = Assert.Single(await Grants(factory, alice.Id));
            await SetMemberships(factory, alice.Id, auth.OrganizationBId);
            aliceB = await IssueToken(factory, alice);
            await SetMemberships(factory, alice.Id, auth.OrganizationAId, auth.OrganizationBId);
            bobA = await IssueToken(factory, bob);

            await AssertCanListTools(factory, aliceAOne, aliceATwo, aliceB, bobA);
            await using var scope = factory.Services.CreateAsyncScope();
            var grants = scope.ServiceProvider.GetRequiredService<ConnectionGrants>();
            Assert.True(await grants.DisconnectAsync(grant.Id, alice.Id, default));
            await AssertDisconnected(factory, aliceAOne, aliceATwo);
        }

        await using var restarted = CreateFactory();
        await AssertDisconnected(restarted, aliceAOne, aliceATwo);
        await AssertCanListTools(restarted, aliceB, bobA);
    }

    private static async Task AssertCanListTools(WebApplicationFactory<Program> factory, params string[] tokens) {
        foreach (var token in tokens) {
            using var http = CreateClient(factory, token);
            await using var client = await ConnectAsync(http);
            Assert.NotEmpty(await client.ListToolsAsync());
        }
    }

    private static async Task AssertDisconnected(WebApplicationFactory<Program> factory, params string[] tokens) {
        foreach (var token in tokens) {
            using var http = CreateClient(factory, token);
            await AssertChallenge(http);
        }
    }

    private static async Task AssertChallenge(HttpClient http, string path = "/mcp", HttpMethod? method = null) {
        using var request = new HttpRequestMessage(method ?? HttpMethod.Post, path);
        if (request.Method == HttpMethod.Post) {
            request.Content = JsonContent.Create(new {
                jsonrpc = "2.0", id = 1, method = "initialize",
                @params = new { protocolVersion = "2025-06-18", capabilities = new { }, clientInfo = new { name = "test", version = "1" } }
            });
        }
        using var response = await http.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(response.Headers.WwwAuthenticate, challenge => challenge.Scheme == "Bearer" &&
            challenge.Parameter!.Contains("resource_metadata=\"https://localhost/.well-known/oauth-protected-resource/mcp\""));
    }

    private WebApplicationFactory<Program> CreateFactory() => fixture.Factory.WithWebHostBuilder(builder => {
        builder.UseSetting("Mcp:Enabled", "true");
        builder.UseSetting("ConnectedApps:Enabled", "true");
        builder.UseSetting("ConnectedApps:Issuer", "https://localhost/");
        builder.UseSetting("UiBaseUrl", "https://ui.example/stepwise/");
    });

    private static async Task<string> IssueToken(WebApplicationFactory<Program> factory, ApplicationUser user) {
        using var browser = CreateBrowser(factory);
        await Login(browser, user.Email!);
        return await Connect(browser);
    }

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory, string token) {
        var http = CreateBrowser(factory);
        http.DefaultRequestHeaders.Authorization = new("Bearer", token);
        return http;
    }

    private static Task<McpClient> ConnectAsync(HttpClient http) => McpClient.CreateAsync(
        new HttpClientTransport(new() { Endpoint = new(http.BaseAddress!, "/mcp"), TransportMode = HttpTransportMode.StreamableHttp }, http));

    private async Task<PageDto> CreateSearchablePageAsync(int organizationId, AuthorizationTestUser user, string name, bool isRunbook) {
        var page = await AuthorizationTestPages.CreateAsync(fixture.Factory, fixture.Authorization,
            organizationId, user, name, isRunbook: isRunbook);
        using var http = fixture.Authorization.CreateClient(fixture.Factory, user);
        var response = await http.PutAsJsonAsync($"/api/v1/orgs/{organizationId}/pages/{page.Id}", new PageUpdateDto { Name = name });
        response.EnsureSuccessStatusCode();
        return page;
    }

    private async Task<PagePublicationDto> PublishAsync(PageDto page, AuthorizationTestUser user, string? text = null) {
        if (text is not null) await AddDraftAsync(page, text);
        using var http = fixture.Authorization.CreateClient(fixture.Factory, user);
        var response = await http.PostAsync($"/api/v1/orgs/{page.OrgId}/pages/{page.Id}/publish", null);
        response.EnsureSuccessStatusCode();
        var publishedPage = await http.GetFromJsonAsync<PageDto>($"/api/v1/orgs/{page.OrgId}/pages/{page.Id}");
        return publishedPage!.CurrentPublication!;
    }

    private async Task AddDraftAsync(PageDto page, string text) {
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var version = await db.DocSnapshots.Where(snapshot => snapshot.DocId == page.DocId).MaxAsync(snapshot => snapshot.Version) + 1;
        db.DocSnapshots.Add(new() {
            DocId = page.DocId, Version = version,
            DocJson = JsonSerializer.SerializeToElement(new {
                type = "doc", content = new[] { new { type = "paragraph", content = new[] { new { type = "text", text } } } },
            }),
        });
        await db.SaveChangesAsync();
    }

    private static async Task<PageReadResponse> ReadPageAsync(McpClient client, Dictionary<string, object?> arguments) {
        var result = await client.CallToolAsync("get_page", arguments);
        Assert.False(result.IsError is true);
        return result.StructuredContent!.Value.Deserialize<PageReadResponse>(new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
    }

    private static void AssertPublication(PagePublicationDto expected, PagePublicationDto actual) =>
        Assert.Equivalent(expected, actual, strict: true);
}
