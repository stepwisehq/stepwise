using OneOf;

using StepWise.Prose.Model;

namespace StepWise.Prose.TestBuilder;
using ChildSpec = OneOf<string, Node, MarkFlat>;
using Tags = Dictionary<string, int>;


public record MarkFlat(List<Node> flat, Tags tag) {}


public static class Builder {
    public static Schema schema { get; set; } = null!;

    public static Node doc(params Node[] nodes) {
        var docType = schema.GetNodeType("doc");
        return docType!.Create(null, Fragment.From(nodes.ToList()));
    }

    public static Node p(params Node[] nodes) {
        var pType = schema.GetNodeType("paragraph");
        return pType!.Create(null, Fragment.From(nodes.ToList()));
    }

    public static Node hr() {
        var hrType = schema.GetNodeType("horizontal_rule");
        return hrType!.Create();
    }

    public static Node br() {
        var brType = schema.GetNodeType("hard_break");
        return brType!.Create();
    }
}