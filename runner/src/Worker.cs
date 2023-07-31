using Grpc.Net.Client;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.DependencyInjection;
using ProtoBuf.Grpc.Client;

using StepWise.Grpc.Services;
using StepWise.Orchestration.Tasks;
using StepWise.Runner.Tasks;
using System.Text.Json;
using Json.Schema;

namespace StepWise.Orchestration.TaskRunner;

public class PluginHost : IPluginHost {
    private TaskRegistry _tasks { get; }

    public PluginHost(TaskRegistry tasks) {
        _tasks = tasks;
    }

    public void RegisterTask<T>(string name, JsonSchema? propSchema) where T : ITask {
        Console.WriteLine($"Registering {typeof(T).Name}");
        _tasks.Register<T>(name, propSchema);
    }
}

public class TaskRunner : BackgroundService
{
    private readonly ILogger<TaskRunner> _logger;
    private readonly IServiceProvider _services;
    private readonly TaskRegistry _tasks;
    private readonly IHostApplicationLifetime _app;
    private readonly RunnerOpts _opts;

    public TaskRunner(
        IOptions<RunnerOpts> opts,
        ILogger<TaskRunner> logger,
        TaskRegistry tasks,
        IServiceProvider services,
        IHostApplicationLifetime app)
    {
        _opts = opts.Value;
        _logger = logger;
        _tasks = tasks;
        _app = app;
        _services = new ServiceCollection()
            .AddSingleton(services.GetService<ILoggerFactory>()!)
            .AddSingleton(new HttpClient())
            .AddSingleton(typeof(ILogger<>), typeof(Logger<>))
            .BuildServiceProvider();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation($"TaskRunner started for job {_opts.JobKey}");
        // using var channel = GrpcChannel.ForAddress("http://localhost:5000");
        // var client = channel.CreateGrpcService<IWorkflowService>();

        // var executions = await client.ListExecutions(new() {OrgId = 1});

        // _logger.LogInformation("GRPC");

        // _logger.LogInformation(executions.Dump());

        // while (!stoppingToken.IsCancellationRequested)
        // {
        //     _logger.LogInformation("Worker running at: {time}", DateTimeOffset.Now);
        //     await Task.Delay(1000, stoppingToken);
        // }

        await using var scope = _services.CreateAsyncScope();
        var task = _tasks.Create("HttpReq", scope.ServiceProvider);


        var props = new HttpReqInput {
            Url = "https://jsonplaceholder.typicode.com/todos/1",
            CaptureData = true
        };

        var ctx = new TaskContext {
            TaskId = Guid.NewGuid(),
            Props = JsonSerializer.SerializeToElement(props)
        };

        var res = await task.Execute(ctx);

        _logger.LogInformation("Result: @{Res}", res);

        _app.StopApplication();
    }
}
