using Microsoft.AspNetCore.Authorization;
using StepWise.Authorization;
using StepWise.Services.Storage;

namespace StepWise.Files;

public static class FilesFeature {
    public static IServiceCollection AddStepWiseFiles(this IServiceCollection services) {
        services.AddScoped<FileSystem>();
        services.AddScoped<PgBlobStorage>();
        services.AddSingleton<IAuthorizationHandler, FileListHandler>();
        services.AddSingleton<IAuthorizationHandler, FileCreateHandler>();
        services.AddSingleton<IAuthorizationHandler, FileAuthorizationHandler>();
        return services;
    }
}
