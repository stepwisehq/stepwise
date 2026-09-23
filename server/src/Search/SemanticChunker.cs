using StepWise.Prose.Model;

namespace StepWise.Search;

public record SemanticChunk(string Text, int From, int To, int TokenCount);

public class SemanticChunker(SemanticEmbeddingProvider provider)
{
    private readonly int _characterTarget = (int)Math.Floor(provider.MaxTokens * 0.9);

    public List<SemanticChunk> Chunk(Node document)
    {
        List<SemanticChunk> chunks = [];

        document.ForEach((node, offset, _) => ChunkNode(document, node, offset, chunks));
        return chunks;
    }

    private void ChunkNode(Node document, Node node, int nodeStart, List<SemanticChunk> chunks)
    {
        if (node.IsText)
        {
            ChunkTextNode(document, node, nodeStart, chunks);
            return;
        }

        if (node.ChildCount == 0)
        {
            AddChunk(document, nodeStart, nodeStart + node.NodeSize, chunks);
            return;
        }

        var childIndex = 0;
        var childOffset = 0;

        while (childIndex < node.ChildCount)
        {
            var candidateEnd = FindCandidateEnd(document, node, nodeStart, childIndex, childOffset);
            var candidateFrom = nodeStart + 1 + childOffset;
            var candidateTo = ChildEnd(node, nodeStart, candidateEnd);
            var text = Extract(document, candidateFrom, candidateTo);

            if (string.IsNullOrWhiteSpace(text))
            {
                Advance(node, ref childIndex, ref childOffset, candidateEnd);
                continue;
            }

            var tokenCount = provider.CountDocumentTokens(text);
            while (tokenCount > provider.MaxTokens && candidateEnd - childIndex > 1)
            {
                candidateEnd--;
                candidateTo = ChildEnd(node, nodeStart, candidateEnd);
                text = Extract(document, candidateFrom, candidateTo);
                tokenCount = provider.CountDocumentTokens(text);
            }

            if (string.IsNullOrWhiteSpace(text))
            {
                Advance(node, ref childIndex, ref childOffset, candidateEnd);
                continue;
            }

            if (tokenCount <= provider.MaxTokens)
            {
                chunks.Add(new(text, candidateFrom, candidateTo, tokenCount));
                Advance(node, ref childIndex, ref childOffset, candidateEnd);
                continue;
            }

            var child = node.Child(childIndex);
            ChunkNode(document, child, candidateFrom, chunks);
            childOffset += child.NodeSize;
            childIndex++;
        }
    }

    private int FindCandidateEnd(Node document, Node node, int nodeStart, int childIndex, int childOffset)
    {
        var candidateFrom = nodeStart + 1 + childOffset;
        var bestEnd = childIndex + 1;
        var bestDistance = long.MaxValue;

        for (var end = childIndex + 1; end <= node.ChildCount; end++)
        {
            var length = Extract(document, candidateFrom, ChildEnd(node, nodeStart, end)).Length;
            var distance = Math.Abs((long)length - _characterTarget);

            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestEnd = end;
            }

            if (length >= _characterTarget)
            {
                break;
            }
        }

        return bestEnd;
    }

    private static int ChildEnd(Node node, int nodeStart, int exclusiveChildIndex)
    {
        var offset = 0;
        for (var index = 0; index < exclusiveChildIndex; index++)
        {
            offset += node.Child(index).NodeSize;
        }

        return nodeStart + 1 + offset;
    }

    private static void Advance(Node node, ref int childIndex, ref int childOffset, int exclusiveChildIndex)
    {
        while (childIndex < exclusiveChildIndex)
        {
            childOffset += node.Child(childIndex).NodeSize;
            childIndex++;
        }
    }

    private void ChunkTextNode(Node document, Node node, int nodeStart, List<SemanticChunk> chunks)
    {
        var text = node.Text ?? "";
        var from = 0;

        while (from < text.Length)
        {
            var scalarLength = char.IsHighSurrogate(text[from]) && from + 1 < text.Length && char.IsLowSurrogate(text[from + 1])
                ? 2
                : 1;
            var to = Math.Min(text.Length, from + Math.Max(_characterTarget, scalarLength));

            if (to < text.Length && to > from && char.IsHighSurrogate(text[to - 1]) && char.IsLowSurrogate(text[to]))
            {
                to--;
            }

            if (to == from)
            {
                to += scalarLength;
            }

            var candidate = text[from..to];
            var tokenCount = provider.CountDocumentTokens(candidate);

            while (tokenCount > provider.MaxTokens && to - from > scalarLength)
            {
                to = PreviousScalarBoundary(text, to);
                candidate = text[from..to];
                tokenCount = provider.CountDocumentTokens(candidate);
            }

            if (tokenCount > provider.MaxTokens)
            {
                throw new InvalidOperationException(
                    $"The token budget of {provider.MaxTokens} cannot fit one Unicode scalar.");
            }

            if (!string.IsNullOrWhiteSpace(candidate))
            {
                chunks.Add(new(candidate, nodeStart + from, nodeStart + to, tokenCount));
            }

            from = to;
        }
    }

    private void AddChunk(Node document, int from, int to, List<SemanticChunk> chunks)
    {
        var text = Extract(document, from, to);
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        var tokenCount = provider.CountDocumentTokens(text);
        if (tokenCount > provider.MaxTokens)
        {
            throw new InvalidOperationException($"The token budget of {provider.MaxTokens} cannot fit this leaf node.");
        }

        chunks.Add(new(text, from, to, tokenCount));
    }

    private static int PreviousScalarBoundary(string text, int position) =>
        position >= 2 && char.IsLowSurrogate(text[position - 1]) && char.IsHighSurrogate(text[position - 2])
            ? position - 2
            : position - 1;

    private static string Extract(Node document, int from, int to) => document.TextBetween(from, to, "\n");
}
