using StepWise.Data.Models;
using StepWise.Orchestration;
using StepWise.Orchestration.Tasks;
using StepWise.Server;
using StepWise.Services;

public class MonitorLoop
{
    private readonly IBackgroundTaskQueue _taskQueue;
    private readonly ILogger _logger;
    private readonly CancellationToken _cancellationToken;
    private readonly IServiceProvider _services;
    private readonly TaskRegistry _tasks;

    public MonitorLoop(IBackgroundTaskQueue taskQueue,
        ILogger<MonitorLoop> logger,
        IHostApplicationLifetime applicationLifetime,
        IServiceProvider services,
        TaskRegistry tasks)
    {
        _taskQueue = taskQueue;
        _logger = logger;
        _cancellationToken = applicationLifetime.ApplicationStopping;
        _services = services;
        _tasks = tasks;
    }

    public void StartMonitorLoop()
    {
        _logger.LogInformation("MonitorAsync Loop is starting.");

        // Run a console user input loop in a background thread
        Task.Run(async () => await MonitorAsync());
    }

    private async ValueTask MonitorAsync()
    {
        _logger.LogInformation("Starting monitor loop");
        while (!_cancellationToken.IsCancellationRequested)
        {
            await Task.Delay(1000);
            await using var scope = _services.CreateAsyncScope();

            var _db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
            var _orch = scope.ServiceProvider.GetRequiredService<OrchestrationService>();
            var _auth = scope.ServiceProvider.GetRequiredService<AuthService>();
            var _user = scope.ServiceProvider.GetRequiredService<UserAccessor>();

            try {
                var taskWorkloads = await _orch.GetTasks();
                if (taskWorkloads is { Count: 0}) continue;

                var work = taskWorkloads[0];
                var exec = work.Execution;
                var step = work.TaskStep;
                var ctx = exec.GetContextSet(new());
                var spec = (TaskStepSpec)step.Spec;
                var input = work.Input;

                var claims = await _auth.GetClaimsPrincipalFor(exec.AuthorId);
                _user.SetUser(claims);


                var task = _tasks.Create(spec.Task, _services);
                var props = spec.RenderInput(input, ctx);
                var result = await task.Execute(new() {
                    Props = props,
                    TaskId = work.Token
                });


                await _orch.TaskSucceed(exec.Id, work.Token, result);
            } catch (Exception e) {
                _logger.LogError(e.StackTrace);
            }
        }
        _logger.LogInformation("Exiting monitor loop");
    }
}