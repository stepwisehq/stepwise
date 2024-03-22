using FluentValidation;

namespace StepWise.Orchestration;


public class WorkflowDefinitionValidator : AbstractValidator<WorkflowSpec> {
    public WorkflowDefinitionValidator() {
        RuleFor(w => w.StartAt).NotEmpty();
        RuleForEach(w => w.Steps).SetValidator(new WorkflowStateValidator());
    }
}

public class WorkflowStateValidator : AbstractValidator<AbstractStepSpec> {
    public WorkflowStateValidator() {
        // RuleFor(ws => ws.Next).NotEmpty();
    }
}