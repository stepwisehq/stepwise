using Microsoft.Extensions.DependencyInjection.Extensions;
using StepWise.Execution;
using StepWise.Server.Runner;

public static class RunnerFeature {
    public static IServiceCollection AddStepWiseRunner(this IServiceCollection services) {
        services.AddOptions<RunnerOptions>().BindConfiguration("Runner")
            .Validate(options => options.MaxConcurrency > 0 && options.LeaseDuration > TimeSpan.Zero
                && options.RenewalInterval > TimeSpan.Zero && options.RenewalInterval < options.LeaseDuration
                && options.PollInterval > TimeSpan.Zero && options.RetryInterval > TimeSpan.Zero,
                "Runner requires positive concurrency and intervals, with renewal shorter than the lease.")
            .ValidateOnStart();
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<ExecutionHost>();
        services.AddSingleton<AttemptReportDelivery>();
        services.AddSingleton<RunnerResultHandler>();
        services.AddSingleton<IComputeDriver, InProcComputeDriver>();
        services.AddSingleton<RunnerService>();
        services.AddHostedService(services => services.GetRequiredService<RunnerService>());
        services.AddHostedService<QueuedHostedService>();
        services.AddSingleton<IBackgroundTaskQueue>(ctx => {
            return new BackgroundTaskQueue(100);
        });
        return services;
    }
}
