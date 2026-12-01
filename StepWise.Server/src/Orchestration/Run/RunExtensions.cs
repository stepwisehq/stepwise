using DotNext.Collections.Generic;
using StepWise.Orchestration;


public static class RunExtensions {
    public static TemplateContextSet GetContextSet(this Run run, Dictionary<string,string> secrets) {
        var step = run.CurrentStep ?? throw new Exception("Unable to generate context without current Run step");

        var set = new TemplateContextSet {
            Run = new() {
                Id = run.Id,
                AuthorId = run.AuthorId,
                StartedAt = run.StartedAt!.Value
            },
            Step = new() {
                Name = step.Name!,
                StartedAt = step.StartedAt!.Value
            },
            Secrets = secrets
        };

        return set;
    }
}