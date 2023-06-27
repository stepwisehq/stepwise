

using System.Text.Json.Nodes;

namespace StepWise.Prose.Model;

public class Node {
    public NodeType Type { get; init; }
    public Attrs Attrs { get; init; }
    public Fragment Content { get; init; } = new(new(), 0);
    public List<Mark> Marks { get; init; } = Mark.None;


    public string? Text { get; init; }


    public int NodeSize => IsLeaf ? 1 : 2 + Content.Size;

    public int ChildCount => Content.ChildCount;

    public Node Child(int index) => Content.Child(index);


    public bool SameMarkup(Node other) {
        return HasMarkup(other.Type, other.Attrs, other.Marks);
    }

    public bool HasMarkup(NodeType type, Attrs? attrs, List<Mark>? marks) {
        return Type == type &&
            Attrs.CompareDeep(Attrs, attrs ?? Type.DefaultAttrs ?? new()) &&
            Mark.SameSet(Marks, marks ?? Mark.None);
    }


    public bool IsText => Type.IsText;

    public bool IsLeaf => Type.IsLeaf;
}