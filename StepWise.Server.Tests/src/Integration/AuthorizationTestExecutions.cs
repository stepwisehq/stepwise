using System.Text.Json;

namespace StepWise.Server.Tests;

public static class AuthorizationTestExecutions
{
    public static async Task<Guid> CreateAsync(
        CustomWebApplicationFactory<Program> factory,
        AuthorizationTestContext authorization,
        int organizationId,
        AuthorizationTestUser user,
        string name,
        StepWise.Orchestration.WorkflowSpec definition)
    {
        var workflow = await AuthorizationTestWorkflows.CreateAsync(
            factory,
            organizationId,
            user.Id,
            name,
            definition);
        using var client = authorization.CreateClient(factory, user);
        var response = await client.PostAsync(
            $"/api/v1/orgs/{organizationId}/workflows/{workflow.Id}/executions",
            null);
        response.EnsureSuccessStatusCode();
        var execution = await response.Content.ReadFromJsonAsync<JsonElement>();
        return execution.GetProperty("id").GetGuid();
    }
}
