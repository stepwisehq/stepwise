using System.Security.Cryptography;
using StepWise.Data.Models;
using StepWise.Encryption;
using StepWise.KeyValueStorage;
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
            var _enc = scope.ServiceProvider.GetRequiredService<EncryptionService>();

            try {
                var taskWorkloads = await _orch.GetTasks();
                if (taskWorkloads is { Count: 0}) continue;

                var work = taskWorkloads[0];
                var exec = work.Execution;
                var step = work.TaskStep;
                var ctx = work.Context;
                var spec = (TaskStepSpec)step.Spec;
                var input = work.Input;
                var keyValues = work.KeyValues;
                var orgId = exec.OrgId;


                var key = await _enc.GetKey(orgId);
                var secretKeyValues = keyValues.Where(kv => kv.Type == KeyValueType.Secret).ToList();
                secretKeyValues.ForEach(kv => kv.Value = kv.Value is null ? null : key.Decrypt(kv.Value));
                var variableKeyValues = keyValues.Where(kv => kv.Type == KeyValueType.Variable).ToList();

                var variables = variableKeyValues.ToDictionary(kv => kv.Name, kv => kv.ValueString());
                var secrets = secretKeyValues.ToDictionary(kv => kv.Name, kv => kv.ValueString());


                ctx = ctx with {
                    Secrets = secrets,
                    Vars = variables
                };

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
                _logger.LogError(e.ToString());
            }
        }
        _logger.LogInformation("Exiting monitor loop");
    }
}