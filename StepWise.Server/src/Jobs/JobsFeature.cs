using Microsoft.AspNetCore.Authorization;
using StepWise.Authorization;
using StepWise.Services;

namespace StepWise.Jobs;

public static class JobsFeature {
    public static IServiceCollection AddStepWiseJobs(this IServiceCollection services) {
        services.AddScoped<JobService>();
        services.AddSingleton<IAuthorizationHandler, JobAuthorizationHandler>();
        return services;
    }
}
