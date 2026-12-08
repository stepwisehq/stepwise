using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StepWise.Execution;
using StepWise.Orchestration;
using StepWise.Services;

namespace StepWise.Server.Runner;

public class ExecutionHost(IServiceProvider services, RunnerResultHandler reports) {
    public async Task ExecuteAsync(ExecutionAssignment assignment, CancellationToken cancellationToken) {
        var binding = reports.Take(assignment.Ticket);
        if (binding is null) return;

        var execution = ActivatorUtilities.CreateInstance<LocalTaskExecutionServices>(services, binding);
        var executor = ActivatorUtilities.CreateInstance<TaskExecutor>(services, execution);
        try {
            await executor.ExecuteAsync(cancellationToken);
        } catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
    }
}

internal class LocalTaskExecutionServices(
    LocalAttemptBinding binding,
    IServiceScopeFactory scopes,
    AuthService auth,
    UserAccessor user,
    AttemptReportDelivery delivery) : ITaskExecutionServices {
    public async Task<PreparedAttempt> GetAssignmentAsync(CancellationToken cancellationToken) {
        await using var scope = scopes.CreateAsyncScope();
        var attempt = await scope.ServiceProvider.GetRequiredService<TaskAttemptService>()
            .PrepareAsync(binding.Claim, cancellationToken);
        user.SetUser(await auth.GetClaimsPrincipalFor(binding.Claim.AuthorId));
        return attempt with { AttemptId = binding.Ticket };
    }

    public async Task SubmitResultAsync(TaskResult result) {
        // Execution cancellation must not discard an already produced result. Persistence fences late reports.
        if (!await delivery.DeliverAsync(binding, binding.Claim.TaskId, result, binding.ReportingCancellation))
            binding.Abandon();
    }
}

public partial class AttemptReportDelivery(IOptions<RunnerOptions> options, TimeProvider time, ILogger<AttemptReportDelivery> logger) {
    internal async Task<bool> DeliverAsync(LocalAttemptBinding reporter, Guid taskId, TaskResult result, CancellationToken cancellationToken) {
        while (!cancellationToken.IsCancellationRequested) {
            try {
                var disposition = await reporter.ReportAsync(result, cancellationToken);
                ReportDelivered(logger, taskId, disposition);
                return true;
            } catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) {
                break;
            } catch (Exception exception) when (IsTransient(exception)) {
                ReportRetrying(logger, taskId, exception);
            } catch (Exception exception) {
                ReportFailed(logger, taskId, exception);
                return false;
            }

            try {
                await Task.Delay(options.Value.RetryInterval, time, cancellationToken);
            } catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) {
                break;
            }
        }
        ReportUnacknowledged(logger, taskId);
        return false;
    }

    private static bool IsTransient(Exception exception) => exception is IOException or TimeoutException
        or DbException { IsTransient: true }
        || exception is DbUpdateException { InnerException: DbException { IsTransient: true } };

    [LoggerMessage(Level = LogLevel.Error, Message = "Result delivery permanently failed for task {TaskId}; durable reconciliation will resolve ownership")]
    private static partial void ReportFailed(ILogger logger, Guid taskId, Exception exception);

    [LoggerMessage(Level = LogLevel.Information, Message = "Task {TaskId} report {Disposition}")]
    private static partial void ReportDelivered(ILogger logger, Guid taskId, ReportDisposition disposition);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Retrying result delivery for task {TaskId}")]
    private static partial void ReportRetrying(ILogger logger, Guid taskId, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Result delivery deadline reached for task {TaskId}; durable reconciliation will resolve ownership")]
    private static partial void ReportUnacknowledged(ILogger logger, Guid taskId);
}
