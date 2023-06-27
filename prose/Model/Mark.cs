

namespace StepWise.Prose.Model;

public class Mark {
    public required MarkType Type { get; init; }
    public required Attrs Attrs { get; init; }

    public static List<Mark> None { get; } = new();
}