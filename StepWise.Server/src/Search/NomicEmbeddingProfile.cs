using System.Buffers;
using FastBertTokenizer;

namespace StepWise.Search;

public class NomicEmbeddingProfile(BertTokenizer tokenizer, int maxTokens)
{
    public const string ConnectionName = "feature-embeddings";
    public const string ModelId = "nomic-ai/nomic-embed-text-v1.5";
    public const string DocumentPrefix = "search_document: ";
    public const string QueryPrefix = "search_query: ";
    public const int Dimensions = 768;
    public const int DefaultMaxTokens = 2_048;

    public int MaxTokens { get; } = maxTokens > 0
        ? maxTokens
        : throw new ArgumentOutOfRangeException(nameof(maxTokens));

    public static NomicEmbeddingProfile Create() => Create(DefaultMaxTokens);

    internal static NomicEmbeddingProfile Create(int maxTokens)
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

    public string PrepareDocumentInput(string text) => DocumentPrefix + text;

    public string PrepareQueryInput(string text) => QueryPrefix + text;

    public int CountDocumentTokens(string text) => CountTokens(PrepareDocumentInput(text));
}
