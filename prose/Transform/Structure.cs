using StepWise.Prose.Model;

namespace StepWise.Prose.Transform;


public static class Structure {
    public static bool CanCut(Node node, int start, int end) =>
        (start == 0 || node.CanReplace(start, node.ChildCount)) &&
            (end == node.ChildCount || node.CanReplace(0, end));

    public static int? LiftTarget(NodeRange range) {
        var parent = range.Parent;
        var content = parent.Content.CutByIndex(range.StartIndex, range.EndIndex);
        for (var depth = range.Depth;; --depth) {
            var node = range.From.Node(depth);
            int index = range.From.Index(depth), endIndex = range.To.IndexAfter(depth);
            if (depth < range.Depth && node.CanReplace(index, endIndex, content))
                return depth;
            if (depth == 0 || (node.Type.Spec.Isolating ?? false) || !CanCut(node, index, endIndex)) break;
        }
        return null;
    }

    public static void Lift(Transform tr, NodeRange range, int target) {
        var (from, to, depth) = range;

        int gapStart = from.Before(depth + 1), gapEnd = to.After(depth + 1);
        int start = gapStart, end = gapEnd;

        var before = Fragment.Empty;
        var openStart = 0;
        var splitting = false;
        for (var d = depth; d > target; d--) {
            if (splitting || from.Index(d) > 0) {
                splitting = true;
                before = Fragment.From(from.Node(d).Copy(before));
                openStart++;
            } else {
                start--;
            }
        }
        var after = Fragment.Empty;
        var openEnd = 0;
        splitting = false;
        for (var d = depth; d > target; d--) {
            if (splitting || to.After(d + 1) < to.End(d)) {
                splitting = true;
                after = Fragment.From(to.Node(d).Copy(after));
                openEnd++;
            } else {
                end++;
            }
        }

        tr.Step(new ReplaceAroundStep(start, end, gapStart, gapEnd,
                                      new Slice(before.Append(after), openStart, openEnd),
                                      before.Size - openStart, true));
    }

    public static List<(NodeType, Attrs?)>? FindWrapping(
        NodeRange range,
        NodeType nodeType,
        Attrs? attrs = null,
        NodeRange? innerRange = null)
    {
        innerRange ??= range;
        var around = FindWrappingOutside(range, nodeType);
        var inner = around is not null ? FindWrappingInside(innerRange, nodeType) : null;
        if (inner is null) return null;
        return around!.Select(WithAttrs).Append((nodeType, attrs)).Concat(inner.Select(WithAttrs)).ToList();
    }

    public static (NodeType, Attrs?) WithAttrs(NodeType type) =>
        (type, null);

    public static List<NodeType>? FindWrappingOutside(NodeRange range, NodeType type) {
        var parent = range.Parent;
        var startIndex = range.StartIndex;
        var endIndex = range.EndIndex;
        var around = parent.ContentMatchAt(startIndex).FindWrapping(type);
        if (around is null) return null;
        var outer = around.Count > 0 ? around[0] : type;
        return parent.CanReplaceWith(startIndex, endIndex, outer) ? around : null;
    }

    public static List<NodeType>? FindWrappingInside(NodeRange range, NodeType type) {
        var parent = range.Parent;
        var startIndex = range.StartIndex;
        var endIndex = range.EndIndex;
        var inner = parent.Child(startIndex);
        var inside = type.ContentMatch.FindWrapping(inner.Type);
        if (inside is null) return null;
        var lastType = inside.Count > 0 ? inside[^1] : type;
        var innerMatch = lastType.ContentMatch;
        for (var i = startIndex; innerMatch is not null && i < endIndex; i++)
            innerMatch = innerMatch.MatchType(parent.Child(i).Type);
        if (innerMatch is null || !innerMatch.ValidEnd) return null;
        return inside;
    }


}