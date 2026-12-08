using System.Text.Json.Nodes;
using StepWise.Orchestration.Tasks;

namespace StepWise.Execution;

public record PreparedAttempt(Guid TaskId, Guid AttemptId, string Task, JsonNode? Input);

public interface ITaskExecutionServices {
    Task<PreparedAttempt> GetAssignmentAsync(CancellationToken cancellationToken);
    Task SubmitResultAsync(TaskResult result);
}

public class TaskExecutor(TaskRegistry tasks, IServiceProvider services, ITaskExecutionServices execution) {
    public async Task ExecuteAsync(CancellationToken cancellationToken = default) {
        cancellationToken.ThrowIfCancellationRequested();

        PreparedAttempt attempt;
        try {
            attempt = await execution.GetAssignmentAsync(cancellationToken);
        } catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) {
            throw;
        } catch (Exception exception) {
            await execution.SubmitResultAsync(new() {
                Error = "StepWise.PreparationFailed",
                Cause = exception.Message
            });
            return;
        }

        cancellationToken.ThrowIfCancellationRequested();
        ITask? activatedTask = null;
        try {
            TaskResult result;
            try {
                activatedTask = tasks.Create(attempt.Task, services);
                var taskResult = await activatedTask.Execute(new() {
                    TaskId = attempt.TaskId,
                    AttemptId = attempt.AttemptId,
                    Props = attempt.Input
                }, cancellationToken);

                result = taskResult as TaskResult ?? new() {
                    Success = taskResult.Success,
                    Error = taskResult.Error,
                    Cause = taskResult.Cause,
                    Data = taskResult.Data
                };
            } catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) {
                throw;
            } catch (Exception exception) {
                result = new() {
                    Error = "StepWise.TaskError",
                    Cause = exception.Message
                };
            }

            await execution.SubmitResultAsync(result);
        } finally {
            if (activatedTask is IAsyncDisposable asyncDisposable) await asyncDisposable.DisposeAsync();
            else if (activatedTask is IDisposable disposable) disposable.Dispose();
        }
    }
}
