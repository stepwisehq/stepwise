using Microsoft.AspNetCore.Authorization;


namespace StepWise.Authorization;


public static class ServicesConfiguration {
    public static IServiceCollection AddStepWiseAuthorization(this IServiceCollection services) {
        services.AddSingleton<IAuthorizationHandler, OrgAuthorizationHandler>();

        services.AddSingleton<IAuthorizationHandler, JobAuthorizationHandler>();

        services.AddSingleton<IAuthorizationHandler, RunbookListHandler>();
        services.AddSingleton<IAuthorizationHandler, RunbookCreateHandler>();
        services.AddSingleton<IAuthorizationHandler, RunbookAuthorizationHandler>();

        services.AddSingleton<IAuthorizationHandler, DocListHandler>();
        services.AddSingleton<IAuthorizationHandler, DocCreateHandler>();
        services.AddSingleton<IAuthorizationHandler, DocAuthorizationHandler>();

        services.AddSingleton<IAuthorizationHandler, FileListHandler>();
        services.AddSingleton<IAuthorizationHandler, FileCreateHandler>();
        services.AddSingleton<IAuthorizationHandler, FileAuthorizationHandler>();

        services.AddSingleton<IAuthorizationHandler, WorkspaceAuthorizationHandler>();

        return services;
    }
}