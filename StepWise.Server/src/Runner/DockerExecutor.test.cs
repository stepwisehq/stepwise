using Xunit;
using Xunit.Abstractions;
using FluentAssertions;

using StepWise.Dto;
using StepWise.Grpc.Services;
using ProtoBuf.Grpc;
using ProtoBuf.Grpc.Server;



namespace StepWise.Orchestration.Test;

public class DockerExecutorTest(ITestOutputHelper @out)
{
    public ITestOutputHelper Out = @out;

    [Fact(Skip = "Requires the local Docker runner image and development TLS configuration.")]
    public async void BasicExecutionTest() {
        Directory.SetCurrentDirectory("../../../");
        var dir = Directory.GetCurrentDirectory();
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions {
            EnvironmentName = "Test"
        });
        builder.Services.AddCodeFirstGrpc();

        var app = builder.Build();
        app.MapGrpcService<TestRunnerService>();

        app.MapGet("/", () => "Hello World!");

        await app.StartAsync();

        var executor = new DockerExecutor();

        var output = await executor.Execute();
        await app.StopAsync();
    }
}

public class TestRunnerService : IRunnerService {
    public async Task SendTaskSuccess(CallContext context = default) {
        Console.WriteLine("Foo");
    }
    public async Task SendTaskFailure(CallContext context = default) {}
}
