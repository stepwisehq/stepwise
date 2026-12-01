using System.Net;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.ClientModel;
using System.ClientModel.Primitives;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.TestHost;
using OpenAI;

namespace StepWise.Server.Tests;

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

    [Fact]
    public async Task Run_ClientToolAndContinuation_SendStrictProviderSchemas() {
        using var transport = new RecordingProvider();
        using var providerHttp = new HttpClient(transport);
        using var chat = new OpenAIClient(new ApiKeyCredential("test-key"),
            new() { Transport = new HttpClientPipelineTransport(providerHttp) })
            .GetChatClient("test-model").AsIChatClient();
        await using var factory = new AssistantFactory(fixture.ConnectionString, chat);
        using var client = fixture.Authorization.CreateClient(factory, fixture.Authorization.OrganizationAUser);
        client.DefaultRequestHeaders.Add("x-sw-org-id", fixture.Authorization.OrganizationAId.ToString());
        object[] tools = [new {
            name = "replace_document_text", description = "Edit document text.",
            parameters = new {
                type = "object",
                properties = new { contextId = new { type = "string" }, from = new { type = "integer" }, to = new { type = "integer" }, text = new { type = "string" } },
                required = new[] { "contextId", "from", "to", "text" }
            }
        }];
        object user = new { id = "question", role = "user", content = "Append a paragraph." };
        using var first = await client.PostAsJsonAsync("/api/assistant", Request(tools, [user]));
        first.EnsureSuccessStatusCode();
        var firstStream = await first.Content.ReadAsStringAsync();
        Assert.Contains("TOOL_CALL_ARGS", firstStream);
        Assert.DoesNotContain("RUN_ERROR", firstStream);

        using var second = await client.PostAsJsonAsync("/api/assistant", Request(tools, [
            user,
            new { id = "edit", role = "assistant", toolCalls = new[] { new { id = "edit-call", type = "function", function = new { name = "replace_document_text", arguments = RecordingProvider.Arguments } } } },
            new { id = "result", role = "tool", toolCallId = "edit-call", content = "{\"applied\":true}" }
        ]));
        second.EnsureSuccessStatusCode();
        var secondStream = await second.Content.ReadAsStringAsync();
        Assert.Contains("Paragraph added.", secondStream);
        Assert.DoesNotContain("RUN_ERROR", secondStream);

        Assert.Equal(2, transport.Requests.Count);
        foreach (var request in transport.Requests) {
            var functions = request["tools"]!.AsArray().Select(tool => tool!["function"]!).ToList();
            Assert.Contains(functions, function => function["name"]!.GetValue<string>() == "search_pages");
            var edit = Assert.Single(functions, function => function["name"]!.GetValue<string>() == "replace_document_text");
            Assert.Equal("Edit document text.", edit["description"]!.GetValue<string>());
            Assert.True(JsonNode.DeepEquals(JsonSerializer.SerializeToNode(new {
                contextId = new { type = "string" }, from = new { type = "integer" }, to = new { type = "integer" }, text = new { type = "string" }
            }), edit["parameters"]!["properties"]), edit.ToJsonString());
            Assert.All(functions, function => {
                Assert.True(function["strict"]!.GetValue<bool>());
                var schema = function["parameters"]!;
                Assert.False(schema["additionalProperties"]!.GetValue<bool>());
                Assert.Equal(schema["properties"]!.AsObject().Select(pair => pair.Key).Order(),
                    schema["required"]!.AsArray().Select(value => value!.GetValue<string>()).Order());
            });
        }
    }

    private static object Request(object[]? tools = null, object[]? messages = null) => new {
        threadId = "test-thread", runId = Guid.NewGuid().ToString(),
        messages = messages ?? [new { id = "question", role = "user", content = "Find a page." }],
        tools = tools ?? [], context = Array.Empty<object>(), state = new { }, forwardedProps = new { }
    };

    private class AssistantFactory(string connectionString, IChatClient? chatClient = null) : CustomWebApplicationFactory<Program>(connectionString) {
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
            builder.ConfigureTestServices(services => services.AddKeyedSingleton<IChatClient>("test-model", chatClient ?? Chat));
        }
    }

    private class RecordingProvider : HttpMessageHandler {
        public const string Arguments = "{\"contextId\":\"fresh\",\"from\":131,\"to\":131,\"text\":\"New paragraph.\"}";
        public List<JsonNode> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) {
            Requests.Add(JsonNode.Parse(await request.Content!.ReadAsStringAsync(cancellationToken))!);
            var first = Requests.Count == 1;
            object delta = first
                ? new { role = "assistant", tool_calls = new[] { new { index = 0, id = "edit-call", type = "function", function = new { name = "replace_document_text", arguments = Arguments } } } }
                : new { role = "assistant", content = "Paragraph added." };
            var chunk = JsonSerializer.Serialize(new {
                id = "completion", @object = "chat.completion.chunk", created = 1, model = "test-model",
                choices = new[] { new { index = 0, delta, finish_reason = first ? "tool_calls" : "stop" } }
            });
            return new(HttpStatusCode.OK) { Content = new StringContent($"data: {chunk}\n\ndata: [DONE]\n\n", Encoding.UTF8, "text/event-stream") };
        }
    }

    private class ToolCallingChatClient : IChatClient {
        public int Calls { get; private set; }

        public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages,
            ChatOptions? options = null, [EnumeratorCancellation] CancellationToken cancellationToken = default) {
            Calls++;
            Assert.Contains(options!.Tools!, tool => tool.Name == "search_pages");
            Assert.Equal(true, options.AdditionalProperties?["strict"]);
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
