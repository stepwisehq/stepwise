using System.Text.Json.Nodes;


namespace StepWise.Orchestration;

public class PassStep : Step {
    // Entity Framework constructor
    private PassStep(string key) : base(key) {}

    public PassStep(Guid id, int orgId, string key, PassStepSpec step)
    : base(id, orgId, key, step) {}

    public override bool IsSatisfyingRequirements() => true;

    public Command Tick(JsonNode? input) {
        input = Spec.RenderInput(input);
        if (IsSatisfyingRequirements()) {
            End(StepStatus.Succeeded);
            var output = Spec.RenderOutput(input, input);
            Command command = Spec.IsTerminal ? Command.Succeed(output) : Command.Continue(NextStepKey, output);
            return command;
        }
        else return Command.Hold();
    }
}