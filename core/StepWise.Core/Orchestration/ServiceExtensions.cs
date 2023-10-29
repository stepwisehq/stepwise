using Microsoft.Extensions.DependencyInjection;

using FluentValidation;

namespace StepWise.Orchestration;

public static class StepWiseOrchestrationServiceExtensions {
    public static IServiceCollection AddStepWiseOrchestration(this IServiceCollection services) {
        services.AddScoped<IValidator<WorkflowSpec>, WorkflowDefinitionValidator>();

        return services;
    }
}