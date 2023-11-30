using Grpc.Net.Client;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.DependencyInjection;
using ProtoBuf.Grpc.Client;

using StepWise.Grpc.Services;
using StepWise.Orchestration.Tasks;
using StepWise.Extensibility;
using StepWise.Runner.Tasks;
using System.Text.Json;
using Json.Schema;

namespace StepWise.Orchestration.TaskRunner;



public class TaskRunner : BackgroundService
{
    private readonly ILogger<TaskRunner> _logger;
    private readonly IServiceProvider _services;
    private readonly TaskRegistry _tasks;
    private readonly IHostApplicationLifetime _app;
    private readonly RunnerOpts _opts;
    private readonly IPluginLoader _pluginLoader;

    public TaskRunner(
        IOptions<RunnerOpts> opts,
        ILogger<TaskRunner> logger,
        TaskRegistry tasks,
        IServiceProvider services,
        IHostApplicationLifetime app,
        IPluginLoader pluginLoader)
    {
        _opts = opts.Value;
        _logger = logger;
        _tasks = tasks;
        _app = app;
        _pluginLoader = pluginLoader;
        _services = new ServiceCollection()
            .AddSingleton(services.GetService<ILoggerFactory>()!)
            .AddSingleton(new HttpClient())
            .AddSingleton(typeof(ILogger<>), typeof(Logger<>))
            .BuildServiceProvider();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Loading plugins");
        await _pluginLoader.LoadPluginsAsync();
        _logger.LogInformation($"TaskRunner started for job {_opts.JobKey}");

        try {
            var httpClientHandler = new HttpClientHandler {
                // Return `true` to allow certificates that are untrusted/invalid
                ServerCertificateCustomValidationCallback =
                HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
            };
            var httpClient = new HttpClient(httpClientHandler);
            using var channel = GrpcChannel.ForAddress("https://localhost:5000", new GrpcChannelOptions {
                HttpClient = httpClient
            });
            var runnerClient = channel.CreateGrpcService<IRunnerService>();

            await runnerClient.SendTaskSuccess();

            // var executions = await client.ListExecutions(new() {OrgId = 1});

            // _logger.LogInformation("GRPC");

            // _logger.LogInformation(executions.Dump());

            // while (!stoppingToken.IsCancellationRequested)
            // {
            //     _logger.LogInformation("Worker running at: {time}", DateTimeOffset.Now);
            //     await Task.Delay(1000, stoppingToken);
            // }

            // await using var scope = _services.CreateAsyncScope();
            // var task = _tasks.Create("HttpReq", scope.ServiceProvider);

            // var props = new HttpReqParams {
            //     Url = "https://jsonplaceholder.typicode.com/todos/1",
            //     CaptureData = true
            // };

            // var ctx = new TaskContext {
            //     TaskId = Guid.NewGuid(),
            //     Props = JsonSerializer.SerializeToElement(props)
            // };

            // var res = await task.Execute(ctx);

            // _logger.LogInformation("Result: @{Res}", res);

            // var client = new HttpClient();

            // var res = await client.GetAsync("https://localhost:5000");

            // Console.WriteLine(await res.Content.ReadAsStringAsync());
        } catch (Exception e) {
            _logger.LogError($"{e.Message}\n\n{e.StackTrace}");
        }
        finally {        _app.StopApplication(); }
    }
}
