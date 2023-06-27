using OneOf;
using OneOf.Types;

namespace StepWise.Prose.Model;

public class Fragment {
    public List<Node> Content { get; init; }
    public int Size { get; init; }

    public Fragment(List<Node> content, int? size = null) {
        Content = content;
        Size = size ?? 0;
        if (size is null) {
            // foreach (var node in content)
            //     Size += node.NodeSize;
        }
    }


    public int ChildCount => Content.Count;

    public Node Child(int index) {
        // Prose-model throws on out of range so we let it happen here.
        return Content[index];
    }

    public Node? MaybeChild(int index) {
        return index >= 0 && index < Content.Count ? Content[index] : null;
    }


    public static Fragment FromArray(List<Node> array) {
        if (array.Count == 0) return Empty;
        List<Node>? joined = new();
        var size = 0;
        for (var i = 0; i < array.Count; i++) {
            var node = array[i];
            size += node.NodeSize;
            if (i > 0 && node.IsText && array[i - 1].SameMarkup(node)) {

            }
        }
    }

    public static Fragment From(OneOf<Fragment, Node, List<Node>, None> nodes) {
        return nodes.Match(
            fragment => fragment,
            node => new Fragment(new List<Node> {node}),
            nodes => FromArray(nodes),
            _ => Empty
        );
    }

    public static Fragment Empty {get;} = new(new List<Node>());
}