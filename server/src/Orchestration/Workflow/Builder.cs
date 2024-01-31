using StepWise.Orchestration;

public static class BuiilderExtensions {
    public static Execution Create(this WorkflowRevision rev, BuildContext? ctx = null) {
        ctx ??= new();
        ctx = ctx with { OrgId = rev.OrgId };

        var executionSteps = rev.Definition.Steps.Select(k => {
            Step step = k.Value switch {
                PromptStepSpec prompt => prompt.Create(k.Key, ctx),
                TaskStepSpec task => new TaskStep(
                    orgId: ctx.OrgId,
                    id: Guid.NewGuid(),
                    key: k.Key,
                    task: task.Task,
                    spec: task
                ),
                PassStepSpec pass => new PassStep(
                    orgId: ctx.OrgId,
                    id: Guid.NewGuid(),
                    key: k.Key,
                    step: pass
                ),
                _ => throw new ArgumentException("Unsupported step type.")
            };

            return step;
        }).ToList();

        var execution = new Execution(rev, executionSteps) {
            AuthorId = ctx.AuthorId
        };
        return execution;
    }

    public static PromptStep Create(this PromptStepSpec spec, string key, BuildContext ctx) {
        ctx ??= new();
        var prompts = spec.Prompts.Select(k => {
            var key = k.Key;
            var statePrompt = k.Value;
            Prompt prompt = statePrompt switch {
                // BooleanPromptSpec => new PromptBool() { Key = key, Name = statePrompt.Name, ExecutionStep = this},
                // TextPromptSpec => new PromptText() { Key = key, Name = statePrompt.Name, ExecutionStep = this},
                ApprovalPromptSpec spec => spec.Create(key, ctx),
                AckPromptSpec => new AckPrompt() { Key = key, Name = statePrompt.Name },
                _ => throw new ArgumentException("Unsupported")
            };
            return prompt;
        }).ToList();

        var step = new PromptStep(
            orgId: ctx.OrgId,
            id: Guid.NewGuid(),
            key: key,
            spec: spec,
            prompts: prompts
        ) {
            // ReferencedGroups = prompts.SelectMany(p => p.Groups).Distinct().ToList(),
            // ReferencedUsers = prompts.SelectMany(p => p.Users).Distinct().ToList()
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