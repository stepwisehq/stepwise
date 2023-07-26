using System.Runtime.InteropServices;
using Grpc.Net.Client;
using ProtoBuf.Grpc.Client;

using StepWise.Grpc.Services;


namespace StepWise.Orchestration.TaskRunner;

public class TaskRunner : BackgroundService
{
    private readonly ILogger<TaskRunner> _logger;

    public TaskRunner(ILogger<TaskRunner> logger)
    {
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var channel = GrpcChannel.ForAddress("http://localhost:5000");
        var client = channel.CreateGrpcService<IWorkflowService>();

        var executions = await client.ListExecutions(new() {OrgId = 1});

        _logger.LogInformation("GRPC");

        _logger.LogInformation(executions.Dump());

        while (!stoppingToken.IsCancellationRequested)
        {
            _logger.LogInformation("Worker running at: {time}", DateTimeOffset.Now);
            await Task.Delay(1000, stoppingToken);
        }
    }
}
