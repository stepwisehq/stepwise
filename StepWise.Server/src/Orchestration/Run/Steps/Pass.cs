using System.Text.Json.Nodes;


namespace StepWise.Orchestration;

public class PassStep : Step {
    // Entity Framework constructor
    private PassStep(string key) : base(key) {}

    public PassStep(Guid id, int orgId, string key, PassStepSpec step)
    : base(id, orgId, key, step) {}

    public override bool IsSatisfyingRequirements() => true;

    public Command Tick(JsonNode? input, TemplateContextSet ctx) {
        End(StepStatus.Succeeded);
        var parameters = Spec.RenderInput(input, ctx);
        var output = Spec.RenderOutput(input, parameters, ctx);
        Command command = Spec.IsTerminal ? Command.Succeed(output) : Command.Continue(NextStepKey, output);
        return command;
    }
}