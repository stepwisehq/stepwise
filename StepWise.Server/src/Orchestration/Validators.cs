using FluentValidation;

namespace StepWise.Orchestration;


public class WorkflowDefinitionValidator : AbstractValidator<WorkflowSpec> {
    public WorkflowDefinitionValidator() {
        RuleFor(w => w.StartAt).NotEmpty().When(w => w.Steps.Count > 0);
        RuleForEach(w => w.Steps).ChildRules(child => {
            child.RuleFor(kv => kv.Value).SetValidator(new WorkflowStateValidator());
        });
    }
}

public class WorkflowStateValidator : AbstractValidator<AbstractStepSpec> {
    public WorkflowStateValidator() {
        // RuleFor(ws => ws.Next).NotEmpty();
    }
}
