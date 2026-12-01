public static class RunnerFeature {
    public static IServiceCollection AddStepWiseRunner(this IServiceCollection services) {
        services.AddSingleton<MonitorLoop>();
        services.AddHostedService(services => services.GetRequiredService<MonitorLoop>());
        services.AddHostedService<QueuedHostedService>();
        services.AddSingleton<IBackgroundTaskQueue>(ctx => {
            return new BackgroundTaskQueue(100);
        });
        return services;
    }
}
