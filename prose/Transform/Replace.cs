using StepWise.Prose.Model;


namespace StepWise.Prose.Transform;

public static class Replace {
    public static ReplaceStep replaceStep(Node doc, int from, int? to = null, Slice? slice = null) {
        to ??= from;
        slice ??= Slice.Empty;

        var _from = doc.Resolve(from);
        var _to = doc.Resolve(to.Value);
        if (FitsTrivially(_from, _to, slice)) return new ReplaceStep(from, to.Value, slice);
        return new Fitter(_from, _to, slice).fit();
    }

    private static bool FitsTrivially(ResolvedPos from, ResolvedPos to, Slice slice) {
        return slice.OpenStart == 0 && slice.OpenEnd == 0 && from.Start() == to.Start() &&
            from.Parent.CanReplace(from.Index(), to.Index(), slice.Content);
    }
}


file class Fitter {

}