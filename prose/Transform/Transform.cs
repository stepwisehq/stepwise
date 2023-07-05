using StepWise.Prose.Model;

namespace StepWise.Prose.Transform;

public class TransformException : Exception {
    public TransformException() : base() { }
    public TransformException(string message) : base(message) {}
    public TransformException(string message, Exception innerException): base(message, innerException) {}
}


public class Transform {
    public List<Step> Steps { get; } = new();
    public List<Node> Docs { get; } = new();
    public Node Doc { get; private set; }
    public Mapping Mapping { get; } = new();

    public Transform(Node doc) {
        Doc = doc;
    }

    public Node Before => Docs.Count > 0 ? Docs[0] : Doc;

    public Transform Step(Step step) {
        var result = MaybeStep(step);
        if (result.Failed is not null) throw new TransformException(result.Failed);
        return this;
    }

    public StepResult MaybeStep(Step step) {
        var result = step.Apply(Doc);
        if (result.Failed is null) AddStep(step, result.Doc!);
        return result;
    }

    public bool DocChanged => Steps.Count > 0;

    public void AddStep(Step step, Node doc) {
        Docs.Add(Doc);
        Steps.Add(step);
        Mapping.AppendMap(step.GetMap());
        Doc = doc;
    }

    public Transform Replace(int from, int? to = null, Slice? slice = null) {
        to ??= from;
        slice ??= Slice.Empty;
        var step =
    }
}