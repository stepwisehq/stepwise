using System.Text.Json.Nodes;


namespace StepWise.Orchestration;

public class PromptStep : Step {
    public List<ResponseRecord>
    Responses { get; init; } = new();

    // Entity Framework constructor
    private PromptStep(string key) : base(key) {}

    public PromptStep(Guid id, int orgId, string key, PromptStepSpec spec, List<Prompt> prompts)
        : base(id, orgId, key, spec)
    {
        prompts.ForEach(p => p.Step = this);
        Prompts = prompts;
    }

    public override bool IsSatisfyingRequirements() =>
        IsSatisfyingPrompts();

    public Command Tick(JsonNode? input) {
        _Tick();
        if (IsSatisfyingRequirements()) {
            End(StepStatus.Succeeded);

            var result = new JsonObject();

            foreach (var prompt in Prompts) {
                result[prompt.Key] = prompt.GetResult();
            }

            var output = Spec.RenderOutput(input, result);
            Command command = Spec.IsTerminal ? Command.Succeed(output) : Command.Continue(NextStepKey, output);
            return command;
        }
        else return Command.Hold();
    }
}