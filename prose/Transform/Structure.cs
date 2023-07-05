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

        }
    }


}