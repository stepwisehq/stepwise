using FluentValidation;

namespace StepWise.Server.Orchestration;


public class WorkflowDefinitionValidator : AbstractValidator<WorkflowDefinition> {
    public WorkflowDefinitionValidator() {
        RuleFor(w => w.StartAt).NotEmpty();
        RuleForEach(w => w.States).ChildRules(child => {
            child.RuleFor(kv => kv.Value).SetValidator(new WorkflowStateValidator());
        });
    }
}

public class WorkflowStateValidator : AbstractValidator<AbstractStep> {
    public WorkflowStateValidator() {
        // RuleFor(ws => ws.Next).NotEmpty();
    }
}