using OpenIddict.Core;

namespace StepWise.ConnectedApps;

internal partial class ConnectionCleanup(IServiceScopeFactory scopeFactory, ILogger<ConnectionCleanup> logger) : BackgroundService {
    protected override async Task ExecuteAsync(CancellationToken stoppingToken) {
        using var timer = new PeriodicTimer(TimeSpan.FromDays(1));
        do {
            try {
                await using var scope = scopeFactory.CreateAsyncScope();
                await PruneAsync(scope.ServiceProvider, DateTimeOffset.UtcNow, stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested) {
                LogCleanupFailure(logger, exception);
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    internal static async Task PruneAsync(IServiceProvider services, DateTimeOffset now, CancellationToken ct) {
        // Redeemed tokens are eligible for pruning but still needed to detect replay until expiry.
        var threshold = now - ConnectedAppsFeature.MaximumRefreshTokenLifetime;
        await services.GetRequiredService<OpenIddictTokenManager<ConnectedToken>>().PruneAsync(threshold, ct);
        await services.GetRequiredService<OpenIddictAuthorizationManager<ConnectionGrant>>().PruneAsync(threshold, ct);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Connected app cleanup failed; will retry on the next daily pass")]
    private static partial void LogCleanupFailure(ILogger logger, Exception exception);
}
