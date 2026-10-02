using System.ClientModel;
using System.Net;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace StepWise.Search;

public class OpenAiEmbeddingClientTests
{
    [Fact]
    public async Task EmbedDocumentsAsync_EmptyInput_DoesNotSendRequest()
    {
        var handler = new EmbeddingHandler();
        using var services = CreateServices(handler);

        Assert.Empty(await services.GetRequiredService<OpenAiEmbeddingClient>().EmbedDocumentsAsync([]));
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task EmbedDocumentsAsync_ReversedResponsesAcrossBatches_PreservesInputOrderAndRequestContract()
    {
        var handler = new EmbeddingHandler();
        using var services = CreateServices(handler);
        var inputs = Enumerable.Range(0, 65).Select(index => index.ToString()).ToList();

        var vectors = await services.GetRequiredService<OpenAiEmbeddingClient>().EmbedDocumentsAsync(inputs);

        Assert.Equal([32, 32, 1], handler.Requests.Select(request => request["input"]!.AsArray().Count));
        Assert.Equal(inputs, handler.Requests.SelectMany(request => request["input"]!.AsArray().Select(value => value!.GetValue<string>())));
        Assert.Equal(Enumerable.Range(0, 65).Select(index => (float)index), vectors.Select(vector => vector[0]));
        Assert.All(handler.Requests, request =>
        {
            Assert.Equal(NomicEmbeddingProfile.ModelId, request["model"]!.GetValue<string>());
            Assert.False(request.ContainsKey("dimensions"));
            Assert.Equal("base64", request["encoding_format"]!.GetValue<string>());
        });
        Assert.Equal("/v1/embeddings", handler.RequestPath);
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("duplicate")]
    [InlineData("negative")]
    [InlineData("out-of-range")]
    [InlineData("fractional")]
    [InlineData("string")]
    public async Task EmbedDocumentsAsync_InvalidIndexes_RejectsResponse(string invalidIndex)
    {
        var handler = new EmbeddingHandler
        {
            ChangeResponse = response =>
            {
                var item = response["data"]![0]!.AsObject();
                if (invalidIndex == "missing") item.Remove("index");
                else item["index"] = invalidIndex switch
                {
                    "duplicate" => JsonValue.Create(0),
                    "negative" => JsonValue.Create(-1),
                    "out-of-range" => JsonValue.Create(2),
                    "fractional" => JsonValue.Create(0.5),
                    _ => JsonValue.Create("one"),
                };
            },
        };
        using var services = CreateServices(handler);

        await Assert.ThrowsAsync<InvalidDataException>(() => services.GetRequiredService<OpenAiEmbeddingClient>()
            .EmbedDocumentsAsync(["0", "1"]));
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("42")]
    [InlineData("\"invalid\"")]
    [InlineData("{}")]
    [InlineData("{\"data\":null}")]
    public async Task EmbedQueryAsync_MalformedSuccessfulResponse_AllowsFullTextFallback(string body)
    {
        using var services = CreateServices(new EmbeddingHandler { ResponseBody = body });

        var exception = await Assert.ThrowsAsync<InvalidDataException>(() => services.GetRequiredService<OpenAiEmbeddingClient>()
            .EmbedQueryAsync("0"));

        Assert.True(RunbookSearchService.ShouldFallBackToFullText(exception));
    }

    [Fact]
    public async Task EmbedQueryAsync_MissingSingletonIndex_RejectsResponse()
    {
        using var services = CreateServices(new EmbeddingHandler
        {
            ChangeResponse = response => response["data"]![0]!.AsObject().Remove("index"),
        });

        await Assert.ThrowsAsync<InvalidDataException>(() => services.GetRequiredService<OpenAiEmbeddingClient>().EmbedQueryAsync("0"));
    }

    [Fact]
    public async Task EmbedDocumentsAsync_WrongCardinality_RejectsResponse()
    {
        using var services = CreateServices(new EmbeddingHandler
        {
            ChangeResponse = response => response["data"]!.AsArray().Clear(),
        });

        await Assert.ThrowsAsync<InvalidDataException>(() => services.GetRequiredService<OpenAiEmbeddingClient>().EmbedDocumentsAsync(["0"]));
    }

    [Theory]
    [MemberData(nameof(InvalidVectors))]
    public async Task EmbedDocumentsAsync_InvalidVector_RejectsResponse(float[] vector)
    {
        using var services = CreateServices(new EmbeddingHandler
        {
            ChangeResponse = response => response["data"]![0]!["embedding"] = Encode(vector),
        });

        await Assert.ThrowsAsync<InvalidDataException>(() => services.GetRequiredService<OpenAiEmbeddingClient>().EmbedDocumentsAsync(["0"]));
    }

    [Fact]
    public async Task EmbedDocumentsAsync_Cancellation_PropagatesToHttpPipeline()
    {
        var handler = new EmbeddingHandler { Delay = Timeout.InfiniteTimeSpan };
        using var services = CreateServices(handler);
        using var cancellation = new CancellationTokenSource();

        var operation = services.GetRequiredService<OpenAiEmbeddingClient>().EmbedDocumentsAsync(["0"], cancellation.Token);
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => operation);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public async Task EmbedDocumentsAsync_FailedBatch_FailsWithoutSdkRetries(int successfulBatches)
    {
        var handler = new EmbeddingHandler { FailAfterRequests = successfulBatches };
        using var services = CreateServices(handler);

        await Assert.ThrowsAsync<ClientResultException>(() => services.GetRequiredService<OpenAiEmbeddingClient>()
            .EmbedDocumentsAsync(Enumerable.Range(0, 33).Select(index => index.ToString()).ToList()));

        Assert.Equal(successfulBatches + 1, handler.Requests.Count);
    }

    [Fact]
    public async Task NamedHttpClient_ScopeDisposed_DisposesClient()
    {
        using var services = CreateServices(new EmbeddingHandler());
        var scope = services.CreateScope();
        var httpClient = scope.ServiceProvider.GetRequiredKeyedService<HttpClient>(OpenAiEmbeddingClient.HttpClientName);

        scope.Dispose();

        await Assert.ThrowsAsync<ObjectDisposedException>(() => httpClient.GetAsync("http://embeddings.test/health"));
    }

    public static TheoryData<float[]> InvalidVectors => new()
    {
        new float[NomicEmbeddingProfile.Dimensions - 1], Vector(float.NaN), Vector(float.PositiveInfinity),
    };

    private static ServiceProvider CreateServices(EmbeddingHandler handler)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Search:SemanticEnabled"] = "true",
            [$"ConnectionStrings:{NomicEmbeddingProfile.ConnectionName}"] =
                $"Endpoint=http://embeddings.test/v1;Model={NomicEmbeddingProfile.ModelId}",
        }).Build();
        var services = new ServiceCollection();
        services.AddStepWiseSearch(configuration);
        services.AddHttpClient(OpenAiEmbeddingClient.HttpClientName).ConfigurePrimaryHttpMessageHandler(() => handler);
        return services.BuildServiceProvider();
    }

    private static float[] Vector(float firstValue)
    {
        var vector = new float[NomicEmbeddingProfile.Dimensions];
        vector[0] = firstValue;
        return vector;
    }

    private static string Encode(float[] vector) => Convert.ToBase64String(MemoryMarshal.AsBytes(vector.AsSpan()));

    private class EmbeddingHandler : HttpMessageHandler
    {
        public List<JsonObject> Requests { get; } = [];
        public string? RequestPath { get; private set; }
        public Action<JsonObject>? ChangeResponse { get; init; }
        public string? ResponseBody { get; init; }
        public int FailAfterRequests { get; init; } = int.MaxValue;
        public TimeSpan Delay { get; init; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var payload = JsonNode.Parse(await request.Content!.ReadAsStringAsync(cancellationToken))!.AsObject();
            Requests.Add(payload);
            RequestPath = request.RequestUri!.AbsolutePath;
            await Task.Delay(Delay, cancellationToken);
            if (Requests.Count > FailAfterRequests) return new(HttpStatusCode.ServiceUnavailable);

            var inputs = payload["input"]!.AsArray();
            var response = JsonSerializer.SerializeToNode(new
            {
                @object = "list",
                model = NomicEmbeddingProfile.ModelId,
                data = inputs.Select((input, index) => new
                {
                    @object = "embedding", index, embedding = Encode(Vector(float.Parse(input!.GetValue<string>()))),
                }).Reverse(),
                usage = new { prompt_tokens = inputs.Count, total_tokens = inputs.Count },
            })!.AsObject();
            ChangeResponse?.Invoke(response);
            return new(HttpStatusCode.OK)
            {
                Content = new StringContent(ResponseBody ?? response.ToJsonString(), System.Text.Encoding.UTF8, "application/json"),
            };
        }
    }
}
