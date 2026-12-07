extern alias AppHost;

using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using Aspire.Hosting.Dotnet;
using AppHostProgram = AppHost::Program;

namespace StepWise.Server.Tests;

public class AssistantHostingTests : IDisposable
{
    private readonly DirectoryInfo _configurationDirectory = Directory.CreateTempSubdirectory("stepwise-assistant-hosting-");

    [Fact]
    public async Task AppHost_ExternalAssistant_UsesEndpointWithoutStartingModel()
    {
        await using var builder = await CreateBuilder(
            [
                "Assistant:Enabled=true",
                "Assistant:DefaultModel=router-model",
                "LocalModel:Enabled=false",
                "Inference:Connections:router:ApiKind=OpenAIChatCompletions",
                "Inference:Connections:router:Endpoint=https://openrouter.ai/api/v1",
                "Inference:Connections:router:ApiKey=test-key",
                "Inference:Models:router-model:Connection=router",
                "Inference:Models:router-model:ModelId=qwen/qwen3.5-4b",
                "Inference:Models:router-model:DisplayName=Router Qwen",
                "Inference:Models:router-model:Generation:Temperature=0.5",
                "Inference:Models:router-model:Generation:TopP=0.9",
                "Inference:Models:router-model:Generation:MaxOutputTokens=1024",
                "DcpPublisher:RandomizePorts=true",
                "Search:SemanticEnabled=false",
            ]);

        Assert.DoesNotContain(builder.Resources, resource => resource.Name == "assistant-model");
        var server = Assert.Single(builder.Resources.OfType<DotnetProjectResource>());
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
            ["SW_Assistant__DefaultModel"] = "router-model",
            ["SW_Inference__Connections__router__ApiKind"] = "OpenAIChatCompletions",
            ["SW_Inference__Connections__router__Endpoint"] = "https://openrouter.ai/api/v1",
            ["SW_Inference__Connections__router__ApiKey"] = "test-key",
            ["SW_Inference__Models__router-model__Connection"] = "router",
            ["SW_Inference__Models__router-model__ModelId"] = "qwen/qwen3.5-4b",
            ["SW_Inference__Models__router-model__DisplayName"] = "Router Qwen",
            ["SW_Inference__Models__router-model__Generation__Temperature"] = "0.5",
            ["SW_Inference__Models__router-model__Generation__TopP"] = "0.9",
            ["SW_Inference__Models__router-model__Generation__MaxOutputTokens"] = "1024",
        }, configuration.EnvironmentVariables.Where(pair => pair.Key.StartsWith("SW_Assistant__") || pair.Key.StartsWith("SW_Inference__"))
            .ToDictionary(pair => pair.Key, pair => pair.Value), strict: true);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AppHost_LocalAssistant_PersistsOnlyOutsideIsolation(bool randomizePorts)
    {
        await using var builder = await CreateBuilder(
            [
                "Assistant:Enabled=true",
                "LocalModel:Enabled=true",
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

    [Fact]
    public async Task AppHost_DisabledAssistant_ForwardsExplicitDisable() {
        await using var builder = await CreateBuilder(
            ["Assistant:Enabled=false", "LocalModel:Enabled=false", "Search:SemanticEnabled=false"]);
        Assert.DoesNotContain(builder.Resources, resource => resource.Name == "assistant-model");
        var server = Assert.Single(builder.Resources.OfType<DotnetProjectResource>());
        await using var app = await builder.BuildAsync();
        var configuration = await ExecutionConfigurationBuilder.Create(server)
            .WithEnvironmentVariablesConfig()
            .BuildAsync(new(new DistributedApplicationExecutionContextOptions(DistributedApplicationOperation.Publish) {
                Services = app.Services,
            }));
        Assert.Equal("false", configuration.EnvironmentVariables.Single(pair => pair.Key == "SW_Assistant__Enabled").Value);
    }

    private Task<IDistributedApplicationTestingBuilder> CreateBuilder(string[] args) =>
        DistributedApplicationTestingBuilder.CreateAsync<AppHostProgram>(args, (_, settings) => {
            settings.ContentRootPath = _configurationDirectory.FullName;
            settings.EnvironmentName = "Test";
        });

    public void Dispose() => _configurationDirectory.Delete(recursive: true);
}
