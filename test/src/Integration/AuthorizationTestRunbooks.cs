using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StepWise.Data.Models;
using StepWise.Dto;

namespace StepWise.Server.Test;

public static class AuthorizationTestRunbooks
{
    public static async Task<RunbookDto> CreateAsync(
        CustomWebApplicationFactory<Program> factory,
        AuthorizationTestContext authorization,
        int organizationId,
        AuthorizationTestUser user,
        string name,
        int? workspaceId = null,
        Guid? parentId = null)
    {
        workspaceId ??= await GetDefaultWorkspaceIdAsync(factory, organizationId);
        using var client = authorization.CreateClient(factory, user);
        var response = await client.PostAsJsonAsync(
            $"/api/v1/orgs/{organizationId}/{workspaceId}/runbooks",
            new RunbookCreateDto {Name = name, ParentId = parentId});
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<RunbookDto>())!;
    }

    public static async Task<int> GetDefaultWorkspaceIdAsync(
        CustomWebApplicationFactory<Program> factory,
        int organizationId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        return await db.Workspaces
            .Where(workspace => workspace.OrgId == organizationId && workspace.IsDefault)
            .Select(workspace => workspace.Id)
            .SingleAsync();
    }
}
