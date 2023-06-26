

using System.Text.Json.Nodes;

namespace StepWise.Prose.Model;

public class Node {
    public NodeType Type { get; init; }
    public Fragment Content { get; init; } = new([], 0);
    public string? Text { get; init; }
    public JsonNode Attrs { get; init; }

    public int NodeSize => IsLeaf ? 1 : 2 + Content.Size;
}