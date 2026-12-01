using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StepWise.Data.Models;
using StepWise.Dto;

namespace StepWise.Server.Tests;

[Collection(ServerIntegrationCollection.Name)]
public class WorkspaceAuthorizationTests(ServerIntegrationFixture fixture)
{
    private readonly CustomWebApplicationFactory<Program> _factory = fixture.Factory;
    private readonly AuthorizationTestContext _authorization = fixture.Authorization;

    public static TheoryData<string> AuthorizedUsers => new()
    {
        nameof(AuthorizationTestContext.OrganizationAUser),
        nameof(AuthorizationTestContext.BothOrganizationsUser),
    };

    public static TheoryData<string> UnauthorizedUsers => new()
    {
        nameof(AuthorizationTestContext.OrganizationBUser),
        nameof(AuthorizationTestContext.NoOrganizationsUser),
    };

    [Theory]
    [MemberData(nameof(AuthorizedUsers))]
    public async Task GetWorkspaces_WithMatchingOrganizationClaim_ReturnsSelectedOrganization(string userProperty)
    {
        var user = _authorization.GetUser(userProperty);
        using var client = _authorization.CreateClient(_factory, user);

        var response = await client.GetAsync(OrganizationWorkspacesPath);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var workspaces = Assert.IsType<List<WorkspaceDto>>(
            await response.Content.ReadFromJsonAsync<List<WorkspaceDto>>());
        Assert.NotEmpty(workspaces);
        Assert.All(workspaces, workspace => Assert.Equal(_authorization.OrganizationAId, workspace.OrgId));
    }

    [Theory]
    [MemberData(nameof(UnauthorizedUsers))]
    public async Task GetWorkspaces_WithoutMatchingOrganizationClaim_ReturnsForbidden(string userProperty)
    {
        var user = _authorization.GetUser(userProperty);
        using var client = _authorization.CreateClient(_factory, user);

        var response = await client.GetAsync(OrganizationWorkspacesPath);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task GetWorkspaces_Unauthenticated_ReturnsUnauthorized()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync(OrganizationWorkspacesPath);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsByteArrayAsync());
    }

    [Theory]
    [MemberData(nameof(AuthorizedUsers))]
    public async Task PostWorkspace_WithMatchingOrganizationClaim_CreatesWorkspace(string userProperty)
    {
        var user = _authorization.GetUser(userProperty);
        using var client = _authorization.CreateClient(_factory, user);
        var name = $"Authorized {Guid.NewGuid():N}";

        var response = await client.PostAsJsonAsync(OrganizationWorkspacesPath, new WorkspaceCreateDto { Name = name });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var workspace = Assert.IsType<WorkspaceDto>(await response.Content.ReadFromJsonAsync<WorkspaceDto>());
        Assert.Equivalent(new
        {
            Name = name,
            OrgId = _authorization.OrganizationAId,
        }, workspace);
        Assert.Equal($"/api/v1/workspaces/{workspace.Id}", response.Headers.Location?.AbsolutePath);

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        Assert.True(await db.Workspaces.AnyAsync(candidate =>
            candidate.Id == workspace.Id &&
            candidate.OrgId == _authorization.OrganizationAId &&
            candidate.Name == name));
    }

    [Theory]
    [MemberData(nameof(UnauthorizedUsers))]
    public async Task PostWorkspace_WithoutMatchingOrganizationClaim_DeniesWithoutCreatingWorkspace(string userProperty)
    {
        var user = _authorization.GetUser(userProperty);
        using var client = _authorization.CreateClient(_factory, user);
        await AssertCreateDeniedWithoutSideEffectsAsync(client, HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task PostWorkspace_Unauthenticated_DeniesWithoutCreatingWorkspace()
    {
        using var client = _factory.CreateClient();
        await AssertCreateDeniedWithoutSideEffectsAsync(client, HttpStatusCode.Unauthorized);
    }

    private string OrganizationWorkspacesPath => $"/api/v1/orgs/{_authorization.OrganizationAId}/workspaces";

    private async Task AssertCreateDeniedWithoutSideEffectsAsync(HttpClient client, HttpStatusCode expectedStatus)
    {
        var name = $"Denied {Guid.NewGuid():N}";
        var countsBefore = await GetWorkspaceCountsAsync();

        var response = await client.PostAsJsonAsync(OrganizationWorkspacesPath, new WorkspaceCreateDto { Name = name });

        Assert.Equal(expectedStatus, response.StatusCode);
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        Assert.False(await db.Workspaces.AnyAsync(workspace => workspace.Name == name));
        Assert.Equal(countsBefore.Workspaces, await db.Workspaces.CountAsync());
        Assert.Equal(countsBefore.ItemContainers, await db.ItemContainers.CountAsync());
    }

    private async Task<(int Workspaces, int ItemContainers)> GetWorkspaceCountsAsync()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        return (await db.Workspaces.CountAsync(), await db.ItemContainers.CountAsync());
    }
}
