using Xunit;
using Xunit.Abstractions;
using FluentAssertions;

using StepWise.Dto;


namespace StepWise.Orchestration.Test;

public class DockerExecutorTest(ITestOutputHelper @out)
{
    public ITestOutputHelper Out = @out;

    [Fact]
    public async void BasicExecutionTest() {
        var builder = WebApplication.CreateBuilder();
        var app = builder.Build();

        app.MapGet("/", () => "Hello World!");

        await app.StartAsync();

        var executor = new DockerExecutor();

        var output = await executor.Execute();
        await app.StopAsync();
    }
}