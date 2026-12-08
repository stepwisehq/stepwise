using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;
using StepWise.Services;

using FluentValidation;

namespace StepWise.Orchestration;

public static class OrchestrationFeature {
    public static IServiceCollection AddStepWiseOrchestration(this IServiceCollection services) {
        services.AddScoped<OrchestrationService>();
        services.AddScoped<TaskAttemptService>();
        services.AddScoped<IValidator<WorkflowSpec>, WorkflowDefinitionValidator>();

        return services;
    }

    public static ModelBuilder ConfigureOrchestration(this ModelBuilder builder) {
        OrchestrationModelConfiguration.Configure(builder);
        return builder;
    }

    public static NpgsqlDbContextOptionsBuilder MapOrchestrationEnums(this NpgsqlDbContextOptionsBuilder options) =>
        options
            .MapEnum<InputType>()
            .MapEnum<RunStatus>()
            .MapEnum<StepStatus>()
            .MapEnum<StepType>();
}
