using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StepWise.Auth;
using StepWise.Data.Models;
using StepWise.Dto;

namespace StepWise.Server.Tests;

[Collection(ServerIntegrationCollection.Name)]
public class WorkspaceControllerIntegrationTests : IDisposable
{
    private readonly CustomWebApplicationFactory<Program> _factory;

    public WorkspaceControllerIntegrationTests(ServerIntegrationFixture fixture)
    {
        _factory = new(fixture.ConnectionString, Environments.Development);
    }

    [Fact]
    public async Task WorkspaceEndpoints_AuthorizedOrganization_CreateListAndGetRoundTrip()
    {
        var (client, user) = await CreateAuthenticatedClientAsync();
        var name = $"Workspace {Guid.NewGuid():N}";

        var createResponse = await client.PostAsJsonAsync(
            $"/api/v1/orgs/{user.OrgId}/workspaces",
            new WorkspaceCreateDto { Name = name });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<WorkspaceDto>();
        Assert.Equivalent(new { Name = name, OrgId = user.OrgId }, created);
        Assert.NotNull(createResponse.Headers.Location);

        var getResponse = await client.GetAsync(createResponse.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        Assert.Equivalent(created, await getResponse.Content.ReadFromJsonAsync<WorkspaceDto>(), strict: true);

        var listResponse = await client.GetAsync($"/api/v1/orgs/{user.OrgId}/workspaces");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var listed = await listResponse.Content.ReadFromJsonAsync<List<WorkspaceDto>>();
        Assert.Contains(listed!, workspace => workspace == created);
    }

    [Fact]
    public async Task WorkspaceEndpoints_DifferentOrganization_ReturnForbidden()
    {
        var (client, _) = await CreateAuthenticatedClientAsync();
        var organizationId = await CreateOrganizationAsync();

        var createResponse = await client.PostAsJsonAsync(
            $"/api/v1/orgs/{organizationId}/workspaces",
            new WorkspaceCreateDto { Name = "Forbidden workspace" });
        var listResponse = await client.GetAsync($"/api/v1/orgs/{organizationId}/workspaces");

        Assert.Equal(HttpStatusCode.Forbidden, createResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, listResponse.StatusCode);
    }

    [Fact]
    public async Task WorkspaceEndpoints_AnonymousRequest_ReturnsUnauthorized()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/orgs/1/workspaces");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    public void Dispose() => _factory.Dispose();

    private async Task<(HttpClient Client, UserDto User)> CreateAuthenticatedClientAsync()
    {
        var client = _factory.CreateClient();
        var auth = await client.GetFromJsonAsync<AuthInfoDto>("/api/v1/auth");
        var developer = Assert.Single(auth!.DevelopmentUsers, user => user.DisplayName == "Developer");
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/dev-login")
        {
            Content = JsonContent.Create(new DevelopmentLoginDto { UserId = developer.Id })
        };
        request.Headers.Add("Origin", client.BaseAddress!.GetLeftPart(UriPartial.Authority));

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var user = await response.Content.ReadFromJsonAsync<UserDto>();
        return (client, Assert.IsType<UserDto>(user));
    }

    private async Task<int> CreateOrganizationAsync()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var organization = new Organization
        {
            Name = "Other organization",
            Key = $"other-{Guid.NewGuid():N}"
        };
        db.Orgs.Add(organization);
        await db.SaveChangesAsync();
        return organization.Id;
    }
}
