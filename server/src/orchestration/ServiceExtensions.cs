using FluentValidation;

namespace StepWise.Server.Orchestration;

public static class StepWiseOrchestrationServiceExtensions {
    public static IServiceCollection AddStepWiseOrchestration(this IServiceCollection services) {
        services.AddScoped<IValidator<WorkflowDefinition>, WorkflowDefinitionValidator>();

        return services;
    }
}