public static class RunnerServiceExtensions {
    public static IServiceCollection AddRunner(this IServiceCollection services) {
        services.AddSingleton<MonitorLoop>();
        services.AddHostedService<QueuedHostedService>();
        services.AddSingleton<IBackgroundTaskQueue>(ctx => {
            return new BackgroundTaskQueue(100);
        });
        return services;
    }
}