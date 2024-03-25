using DotNext.Collections.Generic;
using StepWise.Orchestration;


public static class RunExtensions {
    public static StepContextSet GetContextSet(this Run run) {
        var step = run.CurrentStep ?? throw new Exception("Unable to generate context without current Run step");

        var set = new StepContextSet {
            Run = new() {
                Id = run.Id,
                AuthorId = run.AuthorId,
                StartedAt = run.StartedAt!.Value
            },
            Step = new() {
                Name = step.Name,
                StartedAt = step.StartedAt!.Value
            },
        };

        return set;
    }
}