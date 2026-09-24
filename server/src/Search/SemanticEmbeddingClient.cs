using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace StepWise.Search;

public class SemanticEmbeddingClient(HttpClient httpClient)
{
    public const string HttpClientName = "semantic-embeddings";

    public async Task<List<float[]>> EmbedDocumentsAsync(
        IReadOnlyCollection<string> documentInputs,
        CancellationToken cancellationToken = default) =>
        await EmbedAsync(documentInputs, cancellationToken);

    public async Task<float[]> EmbedQueryAsync(
        string queryInput,
        CancellationToken cancellationToken = default) =>
        (await EmbedAsync([queryInput], cancellationToken))[0];

    private async Task<List<float[]>> EmbedAsync(
        IReadOnlyCollection<string> inputs,
        CancellationToken cancellationToken)
    {
        if (inputs.Count == 0)
        {
            return [];
        }

        var request = new SemanticEmbedRequest(
            SemanticEmbeddingProvider.NomicModel,
            inputs,
            Truncate: false,
            new(SemanticEmbeddingProvider.NomicMaxTokens));
        using var response = await httpClient.PostAsJsonAsync("api/embed", request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new HttpRequestException(
                $"Ollama embedding request failed: {error}",
                inner: null,
                response.StatusCode);
        }

        var result = await response.Content.ReadFromJsonAsync<SemanticEmbedResponse>(cancellationToken);
        var embeddings = result?.Embeddings
            ?? throw new InvalidDataException("Ollama returned an empty embedding response.");

        if (embeddings.Count != inputs.Count)
        {
            throw new InvalidDataException(
                $"Ollama returned {embeddings.Count} embeddings for {inputs.Count} inputs.");
        }

        foreach (var embedding in embeddings)
        {
            if (embedding is null ||
                embedding.Length != SemanticEmbeddingProvider.NomicDimensions ||
                embedding.Any(value => !float.IsFinite(value)))
            {
                throw new InvalidDataException(
                    $"Ollama must return finite {SemanticEmbeddingProvider.NomicDimensions}-dimensional embeddings.");
            }
        }

        return embeddings.Select(embedding => embedding!).ToList();
    }
}

internal record SemanticEmbedRequest(
    string Model,
    IReadOnlyCollection<string> Input,
    bool Truncate,
    SemanticEmbedOptions Options);

internal record SemanticEmbedOptions([property: JsonPropertyName("num_ctx")] int NumCtx);

internal record SemanticEmbedResponse(List<float[]?>? Embeddings);
