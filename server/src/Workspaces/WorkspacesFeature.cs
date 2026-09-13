using Microsoft.AspNetCore.Authorization;
using StepWise.Authorization;

namespace StepWise.Workspaces;

public static class WorkspacesFeature {
    public static IServiceCollection AddStepWiseWorkspaces(this IServiceCollection services) {
        services.AddSingleton<IAuthorizationHandler, WorkspaceAuthorizationHandler>();
        return services;
    }
}
