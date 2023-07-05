using StepWise.Prose.Model;

namespace StepWise.Prose.Transform;


public static class Mark {
    public static void ClearIncompatible(Transform tr, int pos, NodeType parentType, ContentMatch? match = null) {
        match ??= parentType.ContentMatch;
        var node = tr.Doc.NodeAt(pos)!;
        var delSteps = new List<Step>();
        var cur = pos + 1;
        for (var i = 0; i < node.ChildCount; i++) {
            var child = node.Child(i);
            var end = cur + child.NodeSize;
            var allowed = match.MatchType(child.Type);
            if (allowed is null) {
                delSteps.Add(new ReplaceStep(cur, end, Slice.Empty));
            } else {
                match = allowed;
                for (var j = 0; j < child.Marks.Count; j++) if (!parentType.AllowsMarkType(child.Marks[j].Type))
                    tr.Step(new RemoveMarkStep(cur, end, child.Marks[j]));
            }
            cur = end;
        }
        if (!match.ValidEnd) {
            var fill = match.FillBefore(Fragment.Empty, true);
            tr.Replace(cur, cur, new Slice(fill!, 0, 0));
        }
        for (var i = delSteps.Count - 1; i >= 0; i--) tr.Step(delSteps[i]);
    }
}