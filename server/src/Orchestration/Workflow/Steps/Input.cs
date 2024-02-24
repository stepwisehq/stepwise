using System.Text.Json.Nodes;


namespace StepWise.Orchestration;

public class InputStep : Step {
    public List<ResponseRecord>
    Responses { get; init; } = new();

    // Entity Framework constructor
    private InputStep(string key) : base(key) {}

    public InputStep(Guid id, int orgId, string key, InputStepSpec spec, List<Input> inputs)
        : base(id, orgId, key, spec)
    {
        inputs.ForEach(p => p.Step = this);
        Inputs = inputs;
    }

    public override bool IsSatisfyingRequirements() =>
        IsSatisfyingInputs();

    public Command Tick(JsonNode? input) {
        _Tick();
        if (IsSatisfyingRequirements()) {
            End(StepStatus.Succeeded);

            var result = new JsonObject();

            foreach (var stepInput in Inputs) {
                result[stepInput.Key] = stepInput.GetResult();
            }

            var output = Spec.RenderOutput(input, result);
            Command command = Spec.IsTerminal ? Command.Succeed(output) : Command.Continue(NextStepKey, output);
            return command;
        }
        else return Command.Hold();
    }
}