using LinqToDB;
using LinqToDB.Tools;
using StepWise.Data.Models;
using StepWise.Orchestration;
using StepWise.Orchestration.Tasks;
using StepWise.Services;

public class MonitorLoop
{
    private readonly IBackgroundTaskQueue _taskQueue;
    private readonly ILogger _logger;
    private readonly CancellationToken _cancellationToken;
    private readonly IServiceProvider _services;
    private readonly TaskRegistry _tasks;
    private readonly Guid _clientId = Guid.NewGuid();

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
        while (!_cancellationToken.IsCancellationRequested)
        {
            await Task.Delay(5000);
            await using var scope = _services.CreateAsyncScope();
            var _db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
            var _orch = scope.ServiceProvider.GetRequiredService<OrchestrationService>();
            var _jobs = scope.ServiceProvider.GetRequiredService<JobService>();

            try {
                var taskWorkloads = await _orch.GetTasks(1);
                if (taskWorkloads is { Count: 0}) continue;

                var work = taskWorkloads[0];
                var spec = work.Spec;
                var input = work.Input;

                var props = spec.RenderInput(input);

                _logger.LogInformation($"Picked up task");
                var task = _tasks.Create(spec.Task, _services);

                var result = await task.Execute(new() {
                    Props = props,
                    TaskId = work.Token
                });

                await _orch.TaskSucceed(1, work.ExecutionId, work.Token, result);
            } catch (Exception e) {
                _logger.LogError(e.StackTrace);
            }

            // foreach (var work in taskWorkloads) {
            //     try {
            //         var spec = work.Spec;

            //         var task = _tasks.Create(spec.Task, _services);

            //         var parameters = spec.RenderInput(work.Input);

            //         var result = await task.Execute(new() {
            //             Props = parameters,
            //             TaskId = work.Token
            //         });

            //         await _orch.TaskSucceed(1, step.ExecutionId, spec., result);
            //     }
            //     catch (Exception e) {
            //         _logger.LogError(e.ToString());
            //     }
            // }
        }
    }

    private async ValueTask BuildWorkItem(CancellationToken token)
    {
        // Simulate three 5-second tasks to complete
        // for each enqueued work item

        int delayLoop = 0;
        var guid = Guid.NewGuid().ToString();

        _logger.LogInformation("Queued Background Task {Guid} is starting.", guid);

        while (!token.IsCancellationRequested && delayLoop < 3)
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(5), token);
            }
            catch (OperationCanceledException)
            {
                // Prevent throwing if the Delay is cancelled
            }

            delayLoop++;

            _logger.LogInformation("Queued Background Task {Guid} is running. " 
                                   + "{DelayLoop}/3", guid, delayLoop);
        }

        if (delayLoop == 3)
        {
            _logger.LogInformation("Queued Background Task {Guid} is complete.", guid);
        }
        else
        {
            _logger.LogInformation("Queued Background Task {Guid} was cancelled.", guid);
        }
    }
}