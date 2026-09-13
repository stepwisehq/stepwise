using StepWise.Orchestration;
using StepWise.Orchestration.Tasks;
using StepWise.Server;
using StepWise.Services;

public partial class MonitorLoop(
    IServiceScopeFactory scopes,
    IHostEnvironment environment,
    ILogger<MonitorLoop> logger,
    TaskRegistry tasks) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (environment.IsEnvironment("Test")) return;

        MonitorStarted(logger);
        try {
            while (!stoppingToken.IsCancellationRequested) {
                await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
                try {
                    await ProcessNextTaskAsync();
                } catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) {
                    break;
                } catch (Exception exception) {
                    TaskProcessingFailed(logger, exception);
                }
            }
        } catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) {
            // Cancellation interrupts the polling delay during host shutdown.
        } finally {
            MonitorStopped(logger);
        }
    }

    private async Task ProcessNextTaskAsync()
    {
        await using var scope = scopes.CreateAsyncScope();
        var orchestration = scope.ServiceProvider.GetRequiredService<OrchestrationService>();
        var auth = scope.ServiceProvider.GetRequiredService<AuthService>();
        var user = scope.ServiceProvider.GetRequiredService<UserAccessor>();

        var workloads = await orchestration.GetTasks();
        if (workloads is { Count: 0 }) return;

        var work = workloads[0];
        var execution = work.Execution;
        var context = execution.GetContextSet(new());
        var spec = (TaskStepSpec)work.TaskStep.Spec;

        user.SetUser(await auth.GetClaimsPrincipalFor(execution.AuthorId));
        var task = tasks.Create(spec.Task, scope.ServiceProvider);
        var props = spec.RenderInput(work.Input, context);
        // Plugins have no cancellation contract; keep their scope alive until execution completes.
        var result = await task.Execute(new() {
            Props = props,
            TaskId = work.Token
        });
        await orchestration.TaskSucceed(execution.Id, work.Token, result);
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "Starting monitor loop")]
    private static partial void MonitorStarted(ILogger logger);

    [LoggerMessage(EventId = 2, Level = LogLevel.Error, Message = "Monitor task processing failed")]
    private static partial void TaskProcessingFailed(ILogger logger, Exception exception);

    [LoggerMessage(EventId = 3, Level = LogLevel.Information, Message = "Exiting monitor loop")]
    private static partial void MonitorStopped(ILogger logger);
}
