using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using StepWise.Data.Models;
using StepWise.Dto;

namespace StepWise.Server.Test;

[Collection(ServerIntegrationCollection.Name)]
public class McpPageSearchTests(ServerIntegrationFixture fixture) {
    [Fact]
    public async Task SearchPages_HttpClient_ReturnsPagesAndRunbooksInConfiguredOrganization() {
        var auth = fixture.Authorization;
        var query = $"mcp{Guid.NewGuid():N}";
        var page = await CreateSearchablePageAsync(auth.OrganizationAId, auth.OrganizationAUser, query + " guide", false);
        var runbook = await CreateSearchablePageAsync(auth.OrganizationAId, auth.OrganizationAUser, query + " runbook", true);
        await CreateSearchablePageAsync(auth.OrganizationBId, auth.OrganizationBUser, query + " other organization", false);
        foreach (var item in new[] { page, runbook })
            await PublishAsync(item, auth.OrganizationAUser, query + " & restart service.");
        var userId = await CreateUserAsync(auth.OrganizationAId, auth.OrganizationBId);
        await using var factory = CreateFactory(userId, auth.OrganizationAId);
        using var http = auth.CreateClient(factory, auth.OrganizationBUser);
        http.DefaultRequestHeaders.Add("x-sw-org-id", auth.OrganizationBId.ToString());
        await using var client = await ConnectAsync(http);

        var tool = Assert.Single(await client.ListToolsAsync());
        Assert.Equal("search_pages", tool.Name);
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
        var userId = await CreateUserAsync(auth.OrganizationAId);
        await using var factory = CreateFactory(userId, auth.OrganizationAId);
        using var http = auth.CreateClient(factory, auth.OrganizationAUser);
        await using var client = await ConnectAsync(http);
        var arguments = new Dictionary<string, object?> { ["query"] = "membership" };
        Assert.False((await client.CallToolAsync("search_pages", arguments)).IsError is true);

        await using (var scope = fixture.Factory.Services.CreateAsyncScope()) {
            var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
            await db.UserOrgMemberships.Where(membership => membership.UserId == userId).ExecuteDeleteAsync();
        }
        var denied = await client.CallToolAsync("search_pages", arguments);
        Assert.True(denied.IsError);
        Assert.Contains("does not have permission", Assert.IsType<TextContentBlock>(Assert.Single(denied.Content)).Text);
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

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Mcp_MissingConfiguredRecord_FailsClearly(bool missingUser) {
        var userId = missingUser ? Guid.NewGuid() : await CreateUserAsync(fixture.Authorization.OrganizationAId);
        await using var factory = CreateFactory(userId, missingUser ? fixture.Authorization.OrganizationAId : int.MaxValue);
        using var http = factory.CreateClient();
        var response = await http.PostAsync("/mcp", null);
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Contains(missingUser ? "Mcp:UserId" : "Mcp:OrganizationId", await response.Content.ReadAsStringAsync());
    }

    private CustomWebApplicationFactory<Program> CreateFactory(Guid userId, int organizationId) =>
        new McpWebApplicationFactory(fixture.ConnectionString, userId, organizationId);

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

    private async Task PublishAsync(PageDto page, AuthorizationTestUser user, string text) {
        await using (var scope = fixture.Factory.Services.CreateAsyncScope()) {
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
        using var http = fixture.Authorization.CreateClient(fixture.Factory, user);
        var response = await http.PostAsync($"/api/v1/orgs/{page.OrgId}/pages/{page.Id}/publish", null);
        response.EnsureSuccessStatusCode();
    }

    private async Task<Guid> CreateUserAsync(params int[] organizationIds) {
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var id = Guid.CreateVersion7();
        var email = $"mcp-{id}@example.test";
        var result = await users.CreateAsync(new() {
            Id = id, UserName = email, NormalizedUserName = email.ToUpperInvariant(),
            Email = email, NormalizedEmail = email.ToUpperInvariant(), EmailConfirmed = true,
            OrgId = null,
            OrgMemberships = organizationIds.Select(orgId => new UserOrgMembership { OrgId = orgId, IsPrimary = false }).ToList(),
        });
        Assert.True(result.Succeeded, string.Join("; ", result.Errors.Select(error => error.Description)));
        return id;
    }
}

public class McpWebApplicationFactory(string connectionString, Guid userId, int organizationId)
    : CustomWebApplicationFactory<Program>(connectionString, environment: "Test") {
    protected override void ConfigureWebHost(IWebHostBuilder builder) {
        base.ConfigureWebHost(builder);
        builder.UseSetting("Mcp:Enabled", "true");
        builder.UseSetting("Mcp:UserId", userId.ToString());
        builder.UseSetting("Mcp:OrganizationId", organizationId.ToString());
        builder.UseSetting("UiBaseUrl", "https://ui.example/stepwise/");
    }
}
