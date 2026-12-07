using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using StepWise.Assistant;
using Xunit;

namespace StepWise.Inference;

public class InferenceTests {
    [Theory]
    [InlineData("Inference:Connections:router:ApiKind", "Unsupported", "ApiKind")]
    [InlineData("Inference:Connections:router:Endpoint", "/relative", "Endpoint")]
    [InlineData("Inference:Connections:router:ApiKey", "", "ApiKey")]
    [InlineData("Inference:Models:chosen:Connection", "missing", "Connection")]
    [InlineData("Inference:Models:chosen:ModelId", "", "ModelId")]
    [InlineData("Inference:Models:chosen:DisplayName", "", "DisplayName")]
    [InlineData("Inference:Models:chosen:Generation:Temperature", "-1", "Temperature")]
    [InlineData("Inference:Models:chosen:Generation:TopP", "1.1", "TopP")]
    [InlineData("Inference:Models:chosen:Generation:MaxOutputTokens", "0", "MaxOutputTokens")]
    [InlineData("Assistant:DefaultModel", "missing", "Assistant:DefaultModel")]
    [InlineData("Assistant:DefaultModel", "", "Assistant:DefaultModel")]
    public async Task Start_InvalidConfiguration_RejectsWithSettingPath(string key, string value, string error) {
        var settings = Settings();
        settings[key] = value;
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.AddInMemoryCollection(settings);
        builder.Services.AddStepWiseInference(builder.Configuration);
        builder.Services.AddStepWiseAssistant(builder.Configuration);
        using var host = builder.Build();

        var exception = await Record.ExceptionAsync(() => host.StartAsync());
        Assert.NotNull(exception);
        IEnumerable<Exception> failures = exception is AggregateException aggregate
            ? aggregate.Flatten().InnerExceptions : [exception];
        Assert.All(failures, failure => Assert.IsType<OptionsValidationException>(failure));
        Assert.Contains(error, exception.Message);
        Assert.DoesNotContain("test-key", exception.Message);
    }

    [Fact]
    public async Task Start_DisabledAssistantWithoutModels_Succeeds() {
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["Assistant:Enabled"] = "false" });
        builder.Services.AddStepWiseInference(builder.Configuration);
        builder.Services.AddStepWiseAssistant(builder.Configuration);
        using var host = builder.Build();
        await host.StartAsync();
        await host.StopAsync();
    }

    [Fact]
    public async Task GetChatClient_ConfiguredModels_UsesConnectionAndDefaultsWithRequestOverrides() {
        var providerBuilder = WebApplication.CreateBuilder();
        providerBuilder.Configuration.Sources.Clear();
        providerBuilder.Configuration.AddInMemoryCollection();
        providerBuilder.WebHost.UseUrls("http://127.0.0.1:0");
        await using var endpoint = providerBuilder.Build();
        List<(string Authorization, JsonObject Body)> requests = [];
        endpoint.MapPost("/v1/chat/completions", async (HttpRequest request) => {
            requests.Add((request.Headers.Authorization.ToString(),
                (JsonObject)(await JsonNode.ParseAsync(request.Body))!));
            return Results.Json(new {
                id = "completion", @object = "chat.completion", created = 1, model = "provider-model",
                choices = new[] { new { index = 0, message = new { role = "assistant", content = "Hello" }, finish_reason = "stop" } }
            });
        });
        await endpoint.StartAsync();
        var address = endpoint.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();

        var settings = Settings();
        settings["Inference:Connections:router:Endpoint"] = $"{address}/v1";
        settings["Inference:Connections:local:ApiKind"] = "OpenAIChatCompletions";
        settings["Inference:Connections:local:Endpoint"] = $"{address}/v1";
        settings["Inference:Models:other:Connection"] = "LOCAL";
        settings["Inference:Models:other:ModelId"] = "other-upstream";
        settings["Inference:Models:other:DisplayName"] = "Other";
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection().AddStepWiseInference(configuration);
        using var provider = services.BuildServiceProvider();
        var inference = provider.GetRequiredService<InferenceService>();
        var client = inference.GetChatClient("CHOSEN");
        Assert.Same(client, inference.GetChatClient("chosen"));
        var overrides = new ChatOptions { Temperature = 0.2f, MaxOutputTokens = 100, ModelId = "request-model" };

        Assert.Equal("Hello", (await client.GetResponseAsync("Hello")).Text);
        await client.GetResponseAsync("Hello", overrides);
        await inference.GetChatClient("other").GetResponseAsync("Hello");

        Assert.Equivalent(new { Temperature = (float?)0.2f, MaxOutputTokens = (int?)100, TopP = (float?)null, ModelId = "request-model" }, overrides);
        Assert.Equal(3, requests.Count);
        Assert.Equal("Bearer test-key", requests[0].Authorization);
        Assert.Equal("Bearer test-key", requests[1].Authorization);
        Assert.Equal("Bearer local", requests[2].Authorization);
        Assert.True(JsonNode.DeepEquals(JsonSerializer.SerializeToNode(new {
            model = "upstream-model", messages = new[] { new { role = "user", content = "Hello" } },
            temperature = 0.7f, top_p = 0.8f, max_completion_tokens = 2048
        }), requests[0].Body), requests[0].Body.ToJsonString());
        Assert.True(JsonNode.DeepEquals(JsonSerializer.SerializeToNode(new {
            model = "upstream-model", messages = new[] { new { role = "user", content = "Hello" } },
            temperature = 0.2f, top_p = 0.8f, max_completion_tokens = 100
        }), requests[1].Body), requests[1].Body.ToJsonString());
        Assert.True(JsonNode.DeepEquals(JsonSerializer.SerializeToNode(new {
            model = "other-upstream", messages = new[] { new { role = "user", content = "Hello" } }
        }), requests[2].Body), requests[2].Body.ToJsonString());
        await endpoint.StopAsync();
    }

    private static Dictionary<string, string?> Settings() => new() {
        ["Assistant:Enabled"] = "true",
        ["Assistant:DefaultModel"] = "chosen",
        ["Inference:Connections:router:ApiKind"] = "OpenAIChatCompletions",
        ["Inference:Connections:router:Endpoint"] = "http://localhost:1/v1",
        ["Inference:Connections:router:ApiKey"] = "test-key",
        ["Inference:Models:chosen:Connection"] = "router",
        ["Inference:Models:chosen:ModelId"] = "upstream-model",
        ["Inference:Models:chosen:DisplayName"] = "Chosen",
        ["Inference:Models:chosen:Generation:Temperature"] = "0.7",
        ["Inference:Models:chosen:Generation:TopP"] = "0.8",
        ["Inference:Models:chosen:Generation:MaxOutputTokens"] = "2048"
    };
}
