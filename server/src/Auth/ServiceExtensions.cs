using Microsoft.AspNetCore.Authorization;


namespace StepWise.Authorization;


public static class ServicesConfiguration {
    public static IServiceCollection AddStepWiseAuthorization(this IServiceCollection services) {
        services.AddSingleton<IAuthorizationHandler, OrgAuthorizationHandler>();

        services.AddSingleton<IAuthorizationHandler, JobAuthorizationHandler>();

        services.AddSingleton<IAuthorizationHandler, FileListHandler>();
        services.AddSingleton<IAuthorizationHandler, FileCreateHandler>();
        services.AddSingleton<IAuthorizationHandler, FileAuthorizationHandler>();

        services.AddSingleton<IAuthorizationHandler, WorkspaceAuthorizationHandler>();

        return services;
    }
}