using System.Text.Json;
using OpenAI.Embeddings;

namespace StepWise.Search;

public class OpenAiEmbeddingClient(EmbeddingClient client)
{
    public const string HttpClientName = "semantic-embeddings";
    internal const int MaxBatchSize = 32;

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

        List<float[]> embeddings = [];
        foreach (var batch in inputs.Chunk(MaxBatchSize))
        {
            var generated = await GenerateBatchAsync(batch, cancellationToken);
            if (generated.Count != batch.Length)
            {
                throw new InvalidDataException(
                    $"The embedding service returned {generated.Count} embeddings for {batch.Length} inputs.");
            }

            var ordered = generated.OrderBy(embedding => embedding.Index).ToArray();
            for (var index = 0; index < ordered.Length; index++)
            {
                if (ordered[index].Index != index)
                {
                    throw new InvalidDataException("The embedding service returned invalid response indexes.");
                }

                var vector = ordered[index].ToFloats().ToArray();
                if (vector.Length != NomicEmbeddingProfile.Dimensions ||
                    vector.Any(value => !float.IsFinite(value)))
                {
                    throw new InvalidDataException(
                        $"The embedding service must return finite {NomicEmbeddingProfile.Dimensions}-dimensional embeddings.");
                }

                embeddings.Add(vector);
            }
        }

        return embeddings;
    }

    private async Task<OpenAIEmbeddingCollection> GenerateBatchAsync(string[] batch, CancellationToken cancellationToken)
    {
        try
        {
            var result = await client.GenerateEmbeddingsAsync(batch, cancellationToken: cancellationToken);
            using var payload = JsonDocument.Parse(result.GetRawResponse().Content);
            // The SDK defaults an omitted index to zero, which cannot distinguish it from a valid first item.
            foreach (var item in payload.RootElement.GetProperty("data").EnumerateArray())
            {
                if (!item.TryGetProperty("index", out _))
                {
                    throw new InvalidDataException("The embedding service omitted a response index.");
                }
            }

            return result.Value;
        }
        catch (Exception exception) when (exception is InvalidOperationException or ArgumentException or FormatException or KeyNotFoundException)
        {
            throw new InvalidDataException("The embedding service returned an invalid response.", exception);
        }
    }
}
