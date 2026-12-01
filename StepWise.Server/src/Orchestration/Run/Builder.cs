using StepWise.Orchestration;

public static class BuilderExtensions {
    public static Run Create(this WorkflowRevision rev, BuildContext? ctx = null) {
        ctx ??= new();
        ctx = ctx with { OrgId = rev.OrgId };

        var executionSteps = rev.Definition.Steps.Select(k => {
            Step step = k.Value switch {
                InputStepSpec input => input.Create(k.Key, ctx),
                TaskStepSpec task => new TaskStep(
                    orgId: ctx.OrgId,
                    id: Guid.CreateVersion7(),
                    key: k.Key,
                    task: task.Task,
                    spec: task
                ),
                PassStepSpec pass => new PassStep(
                    orgId: ctx.OrgId,
                    id: Guid.CreateVersion7(),
                    key: k.Key,
                    step: pass
                ),
                _ => throw new ArgumentException("Unsupported step type.")
            };

            return step;
        }).ToList();

        var execution = new Run(rev, executionSteps) {
            AuthorId = ctx.AuthorId
        };
        return execution;
    }

    public static InputStep Create(this InputStepSpec spec, string key, BuildContext ctx) {
        ctx ??= new();
        var inputs = spec.Inputs.Select(k => {
            var key = k.Key;
            var stateInput = k.Value;
            Input input = stateInput switch {
                // BooleanPromptSpec => new PromptBool() { Key = key, Name = statePrompt.Name, ExecutionStep = this},
                // TextPromptSpec => new PromptText() { Key = key, Name = statePrompt.Name, ExecutionStep = this},
                // AckInputSpec => new AckInput() { Key = key, Name = stateInput.Name },
                _ => throw new ArgumentException("Unsupported")
            };
            return input;
        }).ToList();

        var users = spec.Review?.Users.Select(u => ctx.UserMap[u]).ToList() ?? [];
        var groups = spec.Review?.Groups.Select(g => ctx.GroupMap[g]).ToList() ?? [];

        var step = new InputStep(
            orgId: ctx.OrgId,
            id: Guid.CreateVersion7(),
            key: key,
            spec: spec,
            inputs: inputs
        ) {
            ReviewUsers = users,
            ReviewGroups = groups
        };

        return step;
    }
}

public record BuildContext {
    public int OrgId { get; init; } = 0;
    public Guid AuthorId { get; init; }
    public Dictionary<string, Guid> UserMap { get; init; } = new();
    public Dictionary<string, Guid> GroupMap { get; init; } = new();
}