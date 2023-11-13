using System.Text.Json;
using System.Text.Json.Nodes;

namespace StepWise.Orchestration;


public abstract class Step {
    public Guid
    Id { get; protected set; } = Guid.NewGuid();
    public StepType
    Type { get; private set; }
    public string
    Key { get; init; }
    public string?
    Name { get; protected set; }
    public int
    OrgId { get; protected set; }
    public StepStatus
    Status { get; protected set; } = StepStatus.Pending;
    public List<Prompt>
    Prompts { get; protected set; } = new();
    public Execution?
    Execution { get; private set; }
    public Guid
    ExecutionId { get; private set; }
    public string?
    NextStepKey { get; private set; }
    public bool
    IsTerminal { get; private set; }
    public DateTime?
    StartedAt { get; set; }
    public DateTime?
    FinishedAt { get; set; }
    public TimeSpan?
    Duration { get; set; }

    public AbstractStepSpec
    Spec { get; set; } = null!;

    // Entity Framework constructor
    protected Step(string key) { Key = key; }

    public Step(Guid id, int orgId, string key, AbstractStepSpec spec)
        : this(orgId, key, spec)
    {
        Id = id;
    }

    public Step(int orgId, string key, AbstractStepSpec spec) {
        OrgId = orgId;
        Key = key;
        Type = spec.Type;
        Spec = spec;
        NextStepKey = spec.Next;
    }

    public bool IsSatisfyingPrompts() =>
        Prompts.Count == 0 || Prompts.All(r => r.IsSatisfied);

    public abstract bool IsSatisfyingRequirements();
    // protected abstract (ExecutionCommand, string?) _Tick(AbstractStepSpec spec);

    protected (ExecutionCommand, string?) _Tick() {
        if (Status == StepStatus.Pending) {
            Status = StepStatus.Running;
            StartedAt = DateTime.UtcNow;
        }

        return (ExecutionCommand.Continue, null);
    }

    public void Respond(Guid responseId, object? value, bool replace = false) {
        var response = Prompts.Find(r => r.Id == responseId);
        if (response is null) throw new Exception("Response not found!");
        Respond(response.Key, value);
    }

    public void Respond(Response resp) {
        var prompt = Prompts.Find(r => r.Key == resp.PromptKey)
        ?? throw new Exception("Prompt not found!");

        // if (prompt.IsSatisfied) return;

        switch ((prompt, resp)) {
            case (AckPrompt ack, AckResponse ackResp):
                ack.Respond(ackResp); break;
            case (ApprovalPrompt approval, ApprovalResponse appResp):
                approval.Respond(appResp); break;
            default:
                throw new Exception($"Unknown prompt and response pair!");
        }
    }

    public virtual void Stop() {
        if (Status is StepStatus.Running) Status = StepStatus.Failed;
    }

    public void Respond(string key, object? value, bool replace = false) {
        var oldResp = Prompts.Find(r => r.Key == key)
        ?? throw new Exception("Prompt not found!");

        if (oldResp.IsSatisfied && !replace) return;
        // oldResp.SetValue(value);
    }

    public void End(StepStatus status) {
        Status = status;
        FinishedAt = DateTime.UtcNow;
        Duration = FinishedAt - StartedAt;
    }
}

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

public class TaskStep : Step {
    public string Task { get; init; }
    public JsonNode? Parameters { get; private set; }
    public JsonNode? TaskOutput { get; private set; }
    public bool IsComplete { get; private set; }
    // Entity Framework constructor
    private TaskStep(string key, string task) : base(key) { Task = task; }

    public TaskStep(Guid id, int orgId, string key, string task, TaskStepSpec spec)
        : base(id, orgId, key, spec) { Task = task; }

    public override bool IsSatisfyingRequirements() =>
        IsSatisfyingPrompts() && IsComplete;

    public void Succeed(ITaskResult result) {
        TaskOutput = result.Data;
        IsComplete = true;
    }

    public Command Tick(JsonNode? input) {
        _Tick();
        if (IsSatisfyingRequirements()) {
            End(StepStatus.Succeeded);
            var result = Spec.RenderOutput(input, TaskOutput);
            Command command = Spec.IsTerminal ? Command.Succeed(TaskOutput) : Command.Continue(NextStepKey, result);
            return command;
        }
        else {
            Parameters = Spec.RenderInput(input);
            return Command.Hold();
        }
    }

    public void Complete() {
        IsComplete = true;
    }
}