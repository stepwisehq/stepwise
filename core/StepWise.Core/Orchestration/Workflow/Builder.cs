using StepWise.Orchestration;

public static class BuiilderExtensions {
    public static Execution Create(this WorkflowRevision rev, Dictionary<string, Guid>? userMap = null) {
        userMap ??= new();
        var workflow = new Execution(rev);

        var executionSteps = Workflow.Definition.Steps.Select(k => {
            var breakpoints = BreakPoints.FindAll(bp => bp.Step == k.Key);

            Step step = k.Value switch {
                PromptStepSpec prompt => new PromptStep(
                    orgId: OrgId,
                    id: Guid.NewGuid(),
                    key: k.Key,
                    breakpoints: breakpoints,
                    step: prompt
                ),
                TaskStepSpec task => new TaskStep(
                    orgId: OrgId,
                    id: Guid.NewGuid(),
                    key: k.Key,
                    breakpoints: breakpoints,
                    step: task
                ),
                PassStepSpec pass => new PassStep(
                    orgId: OrgId,
                    id: Guid.NewGuid(),
                    key: k.Key,
                    breakpoints: breakpoints,
                    step: pass
                ),
                _ => throw new ArgumentException("Unsupported")
            };

            return step;
        }).ToList();

        return workflow;
    }
}