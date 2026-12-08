using System.Collections.Concurrent;
using Microsoft.Extensions.Options;
using StepWise.Execution;
using StepWise.Orchestration;

namespace StepWise.Server.Runner;

public class RunnerOptions {
    public int MaxConcurrency { get; set; } = 1;
    public TimeSpan LeaseDuration { get; set; } = TimeSpan.FromSeconds(30);
    public TimeSpan RenewalInterval { get; set; } = TimeSpan.FromSeconds(10);
    public TimeSpan PollInterval { get; set; } = TimeSpan.FromSeconds(1);
    public TimeSpan RetryInterval { get; set; } = TimeSpan.FromSeconds(1);
}

public partial class RunnerService(
    IServiceScopeFactory scopes,
    IComputeDriver driver,
    RunnerResultHandler results,
    AttemptReportDelivery delivery,
    IOptions<RunnerOptions> options,
    TimeProvider time,
    IHostEnvironment environment,
    ILogger<RunnerService> logger) : BackgroundService {

    protected override async Task ExecuteAsync(CancellationToken stoppingToken) {
        if (environment.IsEnvironment("Test")) return;
        await Task.WhenAll(Enumerable.Range(0, options.Value.MaxConcurrency)
            .Select(_ => WorkerAsync(stoppingToken)).Append(ReconcileAsync(stoppingToken)));
    }

    internal async Task WorkerAsync(CancellationToken stoppingToken) {
        while (!stoppingToken.IsCancellationRequested) {
            try {
                await ProcessNextAsync(stoppingToken);
            } catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) {
                return;
            } catch (Exception exception) {
                RunnerOperationFailed(logger, "dispatch", exception);
            }
            try {
                await Task.Delay(options.Value.PollInterval, time, stoppingToken);
            } catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) {
                return;
            }
        }
    }

    internal async Task ProcessNextAsync(CancellationToken stoppingToken) {
        // Start before the database round trip, so clock skew cannot extend local authority.
        using var lease = new AttemptLease(options.Value.LeaseDuration, time);
        using var executionCancellation = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken, lease.Token);
        var claim = await WithAttempts(service => service.ClaimAsync(options.Value.LeaseDuration, executionCancellation.Token));
        if (claim is null) return;

        AttemptClaimed(logger, claim.TaskId, claim.RunId);
        var binding = results.Bind(claim, lease);
        using var renewalCancellation = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        var renewal = RenewAsync(claim, lease, renewalCancellation.Token);
        try {
            executionCancellation.Token.ThrowIfCancellationRequested();
            ComputeExecution execution;
            try {
                execution = driver.Start(new(binding.Ticket));
            } catch (Exception exception) {
                await delivery.DeliverAsync(binding, claim.TaskId,
                    new() { Error = "StepWise.LaunchFailed", Cause = exception.Message }, lease.Token);
                return;
            }
            using var executionLifetime = execution;
            var stop = StopWhenCancelledAsync(execution, executionCancellation.Token);
            try {
                await execution.Completion;
            } catch (Exception exception) {
                // Compute failure is not a plugin result. Expiry reconciles missing reports, without replay.
                ComputeFailed(logger, claim.TaskId, exception);
            } finally {
                await stop;
            }
        } finally {
            await renewalCancellation.CancelAsync();
            await renewal;
            results.Unbind(binding.Ticket);
        }
    }

    private static async Task StopWhenCancelledAsync(ComputeExecution execution, CancellationToken cancellationToken) {
        var cancelled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var registration = cancellationToken.Register(() => cancelled.TrySetResult());
        if (await Task.WhenAny(execution.Completion, cancelled.Task) == cancelled.Task)
            await execution.RequestStopAsync();
    }

    private async Task RenewAsync(TaskClaim claim, AttemptLease lease, CancellationToken stoppingToken) {
        try {
            while (!lease.IsTerminal && !lease.Token.IsCancellationRequested) {
                await Task.Delay(options.Value.RenewalInterval, time, stoppingToken);
                if (lease.IsTerminal || lease.Token.IsCancellationRequested) return;
                var started = time.GetTimestamp();
                try {
                    var renewal = await WithAttempts(service => service.RenewAsync(claim, options.Value.LeaseDuration, stoppingToken));
                    switch (renewal) {
                        case LeaseRenewalStatus.Active:
                            lease.Renew(options.Value.LeaseDuration - time.GetElapsedTime(started));
                            break;
                        case LeaseRenewalStatus.Terminal:
                            lease.ObserveTerminal();
                            return;
                        case LeaseRenewalStatus.Rejected:
                            lease.Revoke();
                            return;
                    }
                } catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) {
                    return;
                } catch (Exception exception) {
                    RenewalFailed(logger, claim.TaskId, exception);
                }
            }
        } catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }

    private async Task ReconcileAsync(CancellationToken stoppingToken) {
        while (!stoppingToken.IsCancellationRequested) {
            try {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<TaskAttemptService>().ReconcileAsync(stoppingToken);
            } catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) {
                return;
            } catch (Exception exception) {
                RunnerOperationFailed(logger, "reconcile", exception);
            }
            try {
                await Task.Delay(options.Value.PollInterval, time, stoppingToken);
            } catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) {
                return;
            }
        }
    }

    private async Task<T> WithAttempts<T>(Func<TaskAttemptService, Task<T>> operation) {
        await using var scope = scopes.CreateAsyncScope();
        return await operation(scope.ServiceProvider.GetRequiredService<TaskAttemptService>());
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Claimed task {TaskId} in run {RunId}")]
    private static partial void AttemptClaimed(ILogger logger, Guid taskId, Guid runId);

    [LoggerMessage(Level = LogLevel.Error, Message = "Runner operation {Operation} failed")]
    private static partial void RunnerOperationFailed(ILogger logger, string operation, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Lease renewal failed for task {TaskId}")]
    private static partial void RenewalFailed(ILogger logger, Guid taskId, Exception exception);

    [LoggerMessage(Level = LogLevel.Error, Message = "Compute execution or cleanup failed for task {TaskId}")]
    private static partial void ComputeFailed(ILogger logger, Guid taskId, Exception exception);
}

public class RunnerResultHandler(IServiceScopeFactory scopes) {
    private readonly ConcurrentDictionary<Guid, LocalAttemptBinding> pending = new();

    internal LocalAttemptBinding Bind(TaskClaim claim, AttemptLease lease) {
        var binding = new LocalAttemptBinding(this, Guid.NewGuid(), claim, lease);
        if (!pending.TryAdd(binding.Ticket, binding)) throw new InvalidOperationException("Execution ticket is already bound.");
        return binding;
    }

    internal LocalAttemptBinding? Take(Guid ticket) => pending.TryRemove(ticket, out var binding) ? binding : null;
    internal void Unbind(Guid ticket) => pending.TryRemove(ticket, out _);

    public async Task<ReportDisposition> ReportAsync(TaskClaim claim, TaskResult result, CancellationToken cancellationToken) {
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<TaskAttemptService>().CompleteAsync(claim, result, cancellationToken);
    }
}

internal class LocalAttemptBinding(RunnerResultHandler results, Guid ticket, TaskClaim claim, AttemptLease lease) {
    public Guid Ticket => ticket;
    public TaskClaim Claim => claim;
    public CancellationToken ReportingCancellation => lease.Token;
    public void Abandon() => lease.ObserveTerminal();

    public async Task<ReportDisposition> ReportAsync(TaskResult result, CancellationToken cancellationToken) {
        var disposition = await results.ReportAsync(claim, result, cancellationToken);
        if (disposition is ReportDisposition.Accepted or ReportDisposition.AlreadyCommitted) lease.Complete();
        else lease.Revoke();
        return disposition;
    }
}

internal class AttemptLease(TimeSpan duration, TimeProvider time) : IDisposable {
    private readonly CancellationTokenSource expiry = new(duration, time);
    private readonly object gate = new();
    private bool terminal;
    public CancellationToken Token => expiry.Token;
    public bool IsTerminal { get { lock (gate) return terminal; } }

    public void Renew(TimeSpan remaining) {
        lock (gate) {
            if (!terminal && !expiry.IsCancellationRequested)
                expiry.CancelAfter(remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero);
        }
    }

    public void Complete() {
        lock (gate) {
            terminal = true;
            expiry.CancelAfter(Timeout.InfiniteTimeSpan);
        }
    }

    public void ObserveTerminal() {
        // Keep the last delivery window for a lost acknowledgement, without renewing terminal work.
        lock (gate) terminal = true;
    }

    public void Revoke() => expiry.Cancel();
    public void Dispose() => expiry.Dispose();
}
