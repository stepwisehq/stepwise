

using System.Text.Json.Nodes;

namespace StepWise.Prose.Model;

public class NodeList : List<Node>, IContentLike {}

public class Node : IContentLike {
    public NodeType Type { get; init; }
    public Attrs Attrs { get; init; }
    public Fragment Content { get; init; } = new(new(), 0);
    public List<Mark> Marks { get; init; } = Mark.None;

    public string? Text { get; } = null;

    public Node(
        NodeType type,
        Attrs attrs,
        Fragment? content,
        List<Mark>? marks = null)
    {
        Type = type;
        Attrs = attrs;
        Content = content ?? Fragment.Empty;
        Marks = marks ?? Mark.None;
    }


    public int NodeSize => IsLeaf ? 1 : 2 + Content.Size;

    public int ChildCount => Content.ChildCount;

    public Node Child(int index) => Content.Child(index);

    public Node? MaybeChild(int index) => Content.MaybeChild(index);

    public void ForEach(Action<Node, int, int> f) => Content.ForEach(f);

    public void NodesBetween(
        int from,
        int to,
        Func<Node, int, Node?, int, bool> f,
        int startPos = 0)
    {
        Content.NodesBetween(from, to, f, startPos);
    }

    public Node? FirstChild => Content.FirstChild;

    public Node? LastChild => Content.LastChild;

    public bool Eq(Node other) {
        return ReferenceEquals(this, other) || (SameMarkup(other) && Content.Eq(other.Content));
    }

    public bool SameMarkup(Node other) {
        return HasMarkup(other.Type, other.Attrs, other.Marks);
    }

    public bool HasMarkup(NodeType type, Attrs? attrs, List<Mark>? marks) {
        return Type == type &&
            Attrs.CompareDeep(Attrs, attrs ?? Type.DefaultAttrs ?? new()) &&
            Mark.SameSet(Marks, marks ?? Mark.None);
    }

    public Node Copy(Fragment? content = null) {
        if (ReferenceEquals(content, Content)) return this;
        return new Node(Type, Attrs, content, Marks);
    }

    public Node WithMark(List<Mark> marks) {
        return ReferenceEquals(marks, Marks) ? this : new Node(Type, Attrs, Content, marks);
    }

    public Node Cut(int from , int? to) {
        to ??= Content.Size;
        if (from == 0 && to == Content.Size) return this;
        return Copy(Content.Cut(from, to));
    }

    public bool IsBlock => Type.IsBlock;

    public bool IsText => Type.IsText;

    public bool IsLeaf => Type.IsLeaf;

    public bool IsAtom => Type.IsAtom;

    public new string ToString() {
        if (Type.Spec.ToDebugString is not null) return Type.Spec.ToDebugString(this);
        var name = Type.Name;
        if (Content.Size > 0)
            name += $"({Content.ToStringInner()})";
        return Mark.WrapMarks(Marks, name);
    }

    public ContentMatch ContentMatchAt(int index) {
        var match = Type.ContentMatch.MatchFragment(Content, 0, index);
        if (match is null) throw new Exception("Called ContentMatchAt on a node with invalid content");
        return match;
    }

    public bool CanReplace(int from, int to, Fragment? replacement = null, int start = 0, int? end = null) {
        replacement ??= Fragment.Empty;
        var _end = end ?? replacement.ChildCount;
        var one = ContentMatchAt(from).MatchFragment(replacement, start, _end);
        var two = one?.MatchFragment(Content, to);
        if (two is null || !two.ValidEnd) return false;
        for (var i = start; i < _end; i++)
            if (!Type.AllowsMarks(replacement.Child(i).Marks)) return false;
        return true;
    }
}

public class TextNode : Node {
    public new string Text { get; init; }

    public TextNode(NodeType type, Attrs attrs, string content, List<Mark>? marks = null) : base(
        type,
        attrs,
        null,
        marks)
    {
        if (content == String.Empty) throw new ArgumentException("Empty text nodes are not allowed");
        Text = content;
    }

    public TextNode WithText(string text) {
        if (text == Text) return this;
        return new TextNode(Type, Attrs, text, Marks);
    }

    public new TextNode Cut(int from = 0, int? to = null) {
        var _to = to ?? Text.Length;
        if (from == 0 && to == Text.Length) return this;
        return WithText(Text.Substring(from, _to));
    }
}