using System.Net;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.TestHost;

namespace StepWise.Server.Test;

[Collection(ServerIntegrationCollection.Name)]
public class AssistantTests(ServerIntegrationFixture fixture) {
    [Fact]
    public async Task Run_AuthenticatedUser_StreamsBackendToolResultAndAnswer() {
        await using var factory = new AssistantFactory(fixture.ConnectionString);
        using var client = fixture.Authorization.CreateClient(factory, fixture.Authorization.OrganizationAUser);
        client.DefaultRequestHeaders.Add("x-sw-org-id", fixture.Authorization.OrganizationAId.ToString());

        using var response = await client.PostAsJsonAsync("/api/assistant", Request());
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/event-stream", response.Content.Headers.ContentType?.MediaType);
        var stream = await response.Content.ReadAsStringAsync();
        Assert.Contains("RUN_STARTED", stream);
        Assert.DoesNotContain("\"parentRunId\":null", stream);
        Assert.Contains("TOOL_CALL_RESULT", stream);
        Assert.Contains("No pages matched.", stream);
        Assert.Contains("RUN_FINISHED", stream);
        Assert.DoesNotContain("RUN_ERROR", stream);
        Assert.Equal(2, factory.Chat.Calls);
    }

    [Fact]
    public async Task Run_UnauthenticatedOrOtherOrganization_DoesNotCallModel() {
        await using var factory = new AssistantFactory(fixture.ConnectionString);
        using var anonymous = factory.CreateClient();
        using var anonymousResponse = await anonymous.PostAsJsonAsync("/api/assistant", Request());
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousResponse.StatusCode);

        using var client = fixture.Authorization.CreateClient(factory, fixture.Authorization.OrganizationAUser);
        client.DefaultRequestHeaders.Add("x-sw-org-id", fixture.Authorization.OrganizationBId.ToString());
        using var forbidden = await client.PostAsJsonAsync("/api/assistant", Request());
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        Assert.Equal(0, factory.Chat.Calls);
    }

    private static object Request() => new {
        threadId = "test-thread", runId = Guid.NewGuid().ToString(),
        messages = new[] { new { id = "question", role = "user", content = "Find a page." } },
        tools = Array.Empty<object>(), context = Array.Empty<object>(), state = new { }, forwardedProps = new { }
    };

    private class AssistantFactory(string connectionString) : CustomWebApplicationFactory<Program>(connectionString) {
        public ToolCallingChatClient Chat { get; } = new();

        protected override void ConfigureWebHost(IWebHostBuilder builder) {
            base.ConfigureWebHost(builder);
            builder.UseSetting("Assistant:Enabled", "true");
            builder.UseSetting("Assistant:DefaultModel", "test-model");
            builder.UseSetting("Inference:Connections:test:ApiKind", "OpenAIChatCompletions");
            builder.UseSetting("Inference:Connections:test:Endpoint", "http://localhost:1/v1");
            builder.UseSetting("Inference:Models:test-model:Connection", "test");
            builder.UseSetting("Inference:Models:test-model:ModelId", "upstream-test");
            builder.UseSetting("Inference:Models:test-model:DisplayName", "Test model");
            builder.ConfigureTestServices(services => services.AddKeyedSingleton<IChatClient>("test-model", Chat));
        }
    }

    private class ToolCallingChatClient : IChatClient {
        public int Calls { get; private set; }

        public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages,
            ChatOptions? options = null, [EnumeratorCancellation] CancellationToken cancellationToken = default) {
            Calls++;
            Assert.Contains(options!.Tools!, tool => tool.Name == "search_pages");
            var result = messages.SelectMany(message => message.Contents).OfType<FunctionResultContent>().LastOrDefault();
            yield return result is null
                ? new(ChatRole.Assistant, [new FunctionCallContent("search-call", "search_pages",
                    new Dictionary<string, object?> { ["query"] = $"missing{Guid.NewGuid():N}" })]) { MessageId = "search" }
                : new(ChatRole.Assistant, "No pages matched.") { MessageId = "answer" };
            if (result is not null) Assert.Contains("results", result.Result?.ToString());
            await Task.CompletedTask;
        }

        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public object? GetService(Type serviceType, object? serviceKey = null) => null;
        public void Dispose() { }
    }
}
