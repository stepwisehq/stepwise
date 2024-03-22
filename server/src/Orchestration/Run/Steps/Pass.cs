using System.Text.Json.Nodes;


namespace StepWise.Orchestration;

public class PassStep : Step {
    // Entity Framework constructor
    private PassStep() : base() {}

    public PassStep(Guid id, int orgId, PassStepSpec spec)
    : base(id, orgId, spec) {}

    public override bool IsSatisfyingRequirements() => true;

    public Command Tick(JsonNode? input, TemplateContextSet ctx) {
        End(StepStatus.Succeeded);
        var parameters = Spec.RenderInput(input, ctx);
        var output = Spec.RenderOutput(input, parameters, ctx);
        Command command = Spec.IsTerminal ? Command.Succeed(output) : Command.Continue(NextStepKey, output);
        return command;
    }
}