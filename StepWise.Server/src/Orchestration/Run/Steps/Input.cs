using System.Text.Json.Nodes;
using StepWise.Data.Models;


namespace StepWise.Orchestration;

public class InputStep : Step {
    public bool? Approved { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public ApplicationUser? Reviewer { get; set; }
    public Guid? ReviewerId { get; set; }

    public ApplicationUser? Submitter { get; set; }
    public Guid? SubmitterId { get; set; }
    public DateTime? SubmittedAt { get; set; }

    public List<Guid> ReviewUsers { get; set; } = [];
    public List<Guid> ReviewGroups { get; set; } = [];

    // Entity Framework constructor
    private InputStep(string key) : base(key) {}

    public InputStep(Guid id, int orgId, string key, InputStepSpec spec, List<Input> inputs)
        : base(id, orgId, key, spec)
    {
        inputs.ForEach(p => p.Step = this);
        Inputs = inputs;
    }

    private InputStepSpec _spec => (InputStepSpec)Spec;

    public bool IsSatisfyingReview => (_spec.Review is null) || (Approved is not null);

    public bool IsSatisfyingInputs => (_spec.Inputs.Count == 0 && _spec.Review is not null) || SubmittedAt is not null;

    public override bool IsSatisfyingRequirements() => IsSatisfyingInputs && IsSatisfyingReview;

    public Command Tick(JsonNode? input, TemplateContextSet ctx) {
        _Tick();
        if (IsSatisfyingRequirements()) {

            if (Approved is false) {
                End(StepStatus.Failed);
                return Command.Fail();
            }


            End(StepStatus.Succeeded);
            var result = new JsonObject();

            foreach (var stepInput in Inputs) {
                result[stepInput.Key] = stepInput.GetResult();
            }

            var output = Spec.RenderOutput(input, result, ctx);
            Command command = Spec.IsTerminal ? Command.Succeed(output) : Command.Continue(NextStepKey, output);
            return command;
        }
        else return Command.Hold();
    }

    public void Respond(Response response) {
        SubmitterId = response.AuthorId;
        SubmittedAt = DateTime.UtcNow;
    }

    public void Review(Review review) {
        if (_spec.Review is null) throw new Exception("Step does not require review!");
        // if (Approved is not null) throw new Exception("Step has already been reviewed!");
        if (!ReviewUsers.Contains(review.AuthorId)) throw new Exception("User is not in list of reviewers!");

        Approved = review.Decision;
        ReviewedAt = DateTime.UtcNow;
        ReviewerId = review.AuthorId;
    }
}

public record Review {
    public required Guid AuthorId { get; init; }
    public required string StepKey { get; init; }
    public required bool Decision { get; init; }
}

public record Response(Guid AuthorId, string StepKey, Dictionary<string, InputData> values);

public record InputData {}
