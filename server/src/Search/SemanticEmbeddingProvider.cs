using System.Buffers;
using FastBertTokenizer;

namespace StepWise.Search;

public class SemanticEmbeddingProvider(BertTokenizer tokenizer, int maxTokens)
{
    public const string NomicConnectionName = "feature-embeddings";
    public const string NomicModel = "nomic-embed-text:v1.5";
    public const string NomicDocumentPrefix = "search_document: ";
    public const string NomicQueryPrefix = "search_query: ";
    public const int NomicDimensions = 768;
    public const int NomicMaxTokens = 2_048;

    public int MaxTokens { get; } = maxTokens > 0
        ? maxTokens
        : throw new ArgumentOutOfRangeException(nameof(maxTokens));

    public static SemanticEmbeddingProvider CreateNomic() => CreateNomic(NomicMaxTokens);

    internal static SemanticEmbeddingProvider CreateNomic(int maxTokens)
    {
        var tokenizerPath = Path.Combine(
            AppContext.BaseDirectory,
            "resources",
            "SemanticNomicTokenizer.json");

        using var stream = File.OpenRead(tokenizerPath);
        var tokenizer = new BertTokenizer();
        tokenizer.LoadTokenizerJson(stream);
        return new(tokenizer, maxTokens);
    }

    public int CountTokens(string text)
    {
        var capacity = Math.Max(16, checked(text.Length + 2));

        while (true)
        {
            var inputIds = ArrayPool<long>.Shared.Rent(capacity);
            var attentionMask = ArrayPool<long>.Shared.Rent(capacity);

            try
            {
                var count = tokenizer.Encode(
                    text,
                    inputIds.AsSpan(0, capacity),
                    attentionMask.AsSpan(0, capacity));

                if (count < capacity)
                {
                    return count;
                }
            }
            finally
            {
                ArrayPool<long>.Shared.Return(inputIds);
                ArrayPool<long>.Shared.Return(attentionMask);
            }

            capacity = checked(capacity * 2);
        }
    }

    public string PrepareDocumentInput(string text) => NomicDocumentPrefix + text;

    public string PrepareQueryInput(string text) => NomicQueryPrefix + text;

    public int CountDocumentTokens(string text) => CountTokens(PrepareDocumentInput(text));
}
