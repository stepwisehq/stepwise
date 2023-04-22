using FluentValidation;

namespace StepWise.Server.Orchestration;


public class Validators : AbstractValidator<WorkflowDefinition> {
    public Validators() {
        RuleFor(w => w.StartAt).NotEmpty();
        RuleForEach(w => w.States).ChildRules(child => {
            child.RuleFor(kv => kv.Value).SetValidator(new WorkflowStateValidator());
        });
    }
}

public class WorkflowStateValidator : AbstractValidator<AbstractState> {
    public WorkflowStateValidator() {
        // RuleFor(ws => ws.Next).NotEmpty();
    }
}