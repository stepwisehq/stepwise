using OneOf;

using StepWise.Prose.Collections;

namespace StepWise.Prose.Model;

public class Mark {
    public MarkType Type { get; init; }
    public Attrs Attrs { get; init; }

    public Mark(MarkType type, Attrs attrs) {
        Type = type;
        Attrs = attrs;
    }

    public List<Mark> AddToSet(List<Mark> set) {
        List<Mark>? copy = null;
        var placed = false;
        for (var i = 0; i < set.Count; i++) {
            var other = set[i];
            if (Eq(other)) return set;
            if (Type.Excludes(other.Type)) {
                copy ??= set.Slice(0, i);
            } else if (other.Type.Excludes(Type)) {
                return set;
            } else {
                if (!placed && other.Type.Rank > Type.Rank) {
                    copy ??= set.Slice(0, i);
                    copy.Add(this);
                    placed = true;
                }
                copy?.Add(other);
            }
        }
        copy ??= set.ToList();
        if (!placed) copy.Add(this);
        return copy;
    }

    public List<Mark> RemoveFromSet(List<Mark> set) {
        for (var i = 0; i < set.Count; i++) {
            if (Eq(set[i])) {
                var copy = set.Slice(0, i);
                copy.AddRange(set.Slice(i + 1));
                return copy;
            }
        }
        return set;
    }

    public bool IsInSet(List<Mark> set) {
        for (var i = 0; i < set.Count; i++)
            if (Eq(set[i])) return true;
        return false;
    }

    public bool Eq(Mark other) {
        return ReferenceEquals(this, other) ||
            (ReferenceEquals(Type, other.Type) && Attrs.CompareDeep(Attrs, other.Attrs));
    }

    public static bool SameSet(List<Mark> a, List<Mark> b) {
        if (ReferenceEquals(a, b)) return true;
        if (a.Count != b.Count) return false;
        for (var i = 0; i < a.Count; i++)
            if (!a[i].Eq(b[i])) return false;
        return false;
    }

    public static List<Mark> SetFrom(OneOf<Mark, List<Mark>>? marks) {
        if (marks is null) return None;
        return marks.Value.Match(
            mark => new List<Mark> {mark},
            marks => {
                if (marks.Count == 0) return None;
                var copy = marks.ToList();
                copy.Sort((a, b) => a.Type.Rank - b.Type.Rank);
                return copy;
            }
        );
    }

    public static string WrapMarks(List<Mark> marks, string str) {
        for (var i = marks.Count - 1; i >= 0; i--)
            str = $"{marks[i].Type.Name}({str})";
        return str;
    }

    public static List<Mark> None { get; } = new();
}