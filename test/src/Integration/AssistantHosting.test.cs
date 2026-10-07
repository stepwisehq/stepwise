extern alias AppHost;

using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using AppHostProgram = AppHost::Program;

namespace StepWise.Server.Test;

public class AssistantHostingTests
{
    [Fact]
    public async Task AppHost_ExternalAssistant_UsesEndpointWithoutStartingModel()
    {
        await using var builder = await DistributedApplicationTestingBuilder.CreateAsync<AppHostProgram>(
            [
                "Assistant:Enabled=true",
                "Assistant:Endpoint=http://localhost:8000/v1",
                "Assistant:Model=shared-model",
                "Assistant:ApiKey=test-key",
                "DcpPublisher:RandomizePorts=true",
                "Search:SemanticEnabled=false",
            ]);

        Assert.DoesNotContain(builder.Resources, resource => resource.Name == "assistant-model");
        var server = Assert.Single(builder.Resources.OfType<ProjectResource>());
        await using var app = await builder.BuildAsync();
        var configuration = await ExecutionConfigurationBuilder.Create(server)
            .WithEnvironmentVariablesConfig()
            .BuildAsync(new(new DistributedApplicationExecutionContextOptions(DistributedApplicationOperation.Publish)
            {
                Services = app.Services,
            }));
        Assert.Equivalent(new Dictionary<string, string>
        {
            ["SW_Assistant__Enabled"] = "true",
            ["SW_Assistant__Endpoint"] = "http://localhost:8000/v1",
            ["SW_Assistant__Model"] = "shared-model",
            ["SW_Assistant__ApiKey"] = "test-key",
        }, configuration.EnvironmentVariables.Where(pair => pair.Key.StartsWith("SW_Assistant__"))
            .ToDictionary(pair => pair.Key, pair => pair.Value), strict: true);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AppHost_LocalAssistant_PersistsOnlyOutsideIsolation(bool randomizePorts)
    {
        await using var builder = await DistributedApplicationTestingBuilder.CreateAsync<AppHostProgram>(
            [
                "Assistant:Enabled=true",
                "Assistant:Endpoint=",
                $"DcpPublisher:RandomizePorts={randomizePorts}",
                "Search:SemanticEnabled=false",
            ]);

        var model = Assert.Single(builder.Resources.OfType<ContainerResource>(), resource => resource.Name == "assistant-model");
        var endpoint = Assert.Single(model.Annotations.OfType<EndpointAnnotation>());
        var lifetime = model.Annotations.OfType<ContainerLifetimeAnnotation>().SingleOrDefault()?.Lifetime
            ?? ContainerLifetime.Session;

        Assert.Equal(randomizePorts ? ContainerLifetime.Session : ContainerLifetime.Persistent, lifetime);
        Assert.Equal(randomizePorts, endpoint.IsProxied);
        Assert.Equal(randomizePorts ? (int?)null : 8000, endpoint.Port);
        Assert.Equal(8000, endpoint.TargetPort);
    }
}
