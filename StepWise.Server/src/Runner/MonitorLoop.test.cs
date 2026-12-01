using StepWise.Orchestration.Tasks;
using Xunit;

public class MonitorLoopTests {
    [Fact]
    public async Task StopAsync_WhilePolling_CompletesWithoutResolvingWork() {
        var scopes = new TrackingScopes();
        var logger = new MonitorLogger();
        using var monitor = CreateMonitor(scopes, logger);

        await monitor.StartAsync(CancellationToken.None);
        await logger.Started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await monitor.StopAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));

        Assert.True(monitor.ExecuteTask!.IsCompletedSuccessfully);
        Assert.Equal(0, scopes.Created);
        Assert.Equal(0, logger.Errors);
    }

    [Fact]
    public async Task StopAsync_AfterFailedPoll_DisposesScopeAndStopsRetrying() {
        var scopes = new TrackingScopes();
        var logger = new MonitorLogger();
        using var monitor = CreateMonitor(scopes, logger);

        await monitor.StartAsync(CancellationToken.None);
        await logger.Failed.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await monitor.StopAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));

        Assert.True(monitor.ExecuteTask!.IsCompletedSuccessfully);
        Assert.Equal(1, scopes.Created);
        Assert.Equal(scopes.Created, scopes.Disposed);
        Assert.Equal(1, logger.Errors);
    }

    [Fact]
    public async Task StopAsync_DuringScopeDisposal_WaitsForCompletion() {
        var scopes = new TrackingScopes(holdDisposal: true);
        using var monitor = CreateMonitor(scopes, new MonitorLogger());

        await monitor.StartAsync(CancellationToken.None);
        await scopes.Disposing.Task.WaitAsync(TimeSpan.FromSeconds(5));
        var stopping = monitor.StopAsync(CancellationToken.None);
        try {
            Assert.False(stopping.IsCompleted);
            Assert.Equal(0, scopes.Disposed);
        } finally {
            scopes.ReleaseDisposal.TrySetResult();
            await stopping.WaitAsync(TimeSpan.FromSeconds(5));
        }

        Assert.Equal(1, scopes.Disposed);
        Assert.True(monitor.ExecuteTask!.IsCompletedSuccessfully);
    }

    [Fact]
    public async Task Host_TestEnvironment_UsesRegisteredMonitorWithoutPolling() {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { EnvironmentName = "Test" });
        builder.Services.AddSingleton<TaskRegistry>();
        builder.Services.AddStepWiseRunner();
        using var host = builder.Build();

        var monitor = host.Services.GetRequiredService<MonitorLoop>();
        Assert.Same(monitor, host.Services.GetServices<IHostedService>().OfType<MonitorLoop>().Single());
        await host.StartAsync();
        await monitor.ExecuteTask!.WaitAsync(TimeSpan.FromSeconds(5));
        await host.StopAsync();

        Assert.True(monitor.ExecuteTask.IsCompletedSuccessfully);
    }

    private static MonitorLoop CreateMonitor(TrackingScopes scopes, MonitorLogger logger) =>
        new(scopes, Host.CreateApplicationBuilder(new HostApplicationBuilderSettings {
            EnvironmentName = "Production"
        }).Environment, logger, new TaskRegistry());

    private class TrackingScopes(bool holdDisposal = false) : IServiceScopeFactory {
        public int Created;
        public int Disposed;
        public TaskCompletionSource Disposing { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource ReleaseDisposal { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        private async ValueTask DisposeScopeAsync() {
            Disposing.TrySetResult();
            if (holdDisposal) await ReleaseDisposal.Task;
            Interlocked.Increment(ref Disposed);
        }

        public IServiceScope CreateScope() {
            Interlocked.Increment(ref Created);
            return new FailingScope(this);
        }

        private class FailingScope(TrackingScopes owner) : IServiceScope, IServiceProvider, IAsyncDisposable {
            public IServiceProvider ServiceProvider => this;
            public object? GetService(Type serviceType) => throw new InvalidOperationException("Work dependency unavailable.");
            public void Dispose() => Interlocked.Increment(ref owner.Disposed);
            public ValueTask DisposeAsync() => owner.DisposeScopeAsync();
        }
    }

    private class MonitorLogger : ILogger<MonitorLoop> {
        public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Failed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public int Errors;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel level, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) {
            if (eventId.Id == 1) Started.TrySetResult();
            if (level != LogLevel.Error) return;
            Interlocked.Increment(ref Errors);
            Failed.TrySetResult();
        }
    }
}
