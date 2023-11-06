using System.Text.Json.Nodes;

namespace StepWise.Orchestration;


public abstract class Step {
    public Guid
    Id { get; protected set; } = Guid.NewGuid();
    public StepType
    Type { get; private set; }
    public string
    Key { get; protected set; }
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

    private AbstractStepSpec?
    _spec { get; set; }

    // Entity Framework constructor
    protected Step(
        Guid id,
        string key,
        string name,
        int orgId,
        StepType type,
        string? nextStepKey,
        StepStatus status)
    {
        Id = id;
        Key = key;
        Name = name;
        OrgId = orgId;
        Type = type;
        NextStepKey = nextStepKey;
        Status = status;
    }

    public Step(Guid id, int orgId, string key, AbstractStepSpec spec)
        : this(orgId, key, spec)
    {
        Id = id;
    }

    public Step(int orgId, string key, AbstractStepSpec spec) {
        OrgId = orgId;
        Key = key;
        Type = spec.Type;
        _spec = spec;
        NextStepKey = spec.Next;
    }

    public bool IsSatisfyingPrompts() =>
        Prompts.Count == 0 || Prompts.All(r => r.IsSatisfied);

    public abstract bool IsSatisfyingRequirements();
    // protected abstract (ExecutionCommand, string?) _Tick(AbstractStepSpec spec);

    protected (ExecutionCommand, string?) _Tick(AbstractStepSpec step) {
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

    public void Respond(string key, Response resp, Guid authorId = new Guid()) {
        var prompt = Prompts.Find(r => r.Key == key)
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
    // public string InputPath { get; init; } = "$";
    // public JsonObject? Parameters { get; init; }
    // public JsonObject? Return { get; init; }
    // public string ReturnPath { get; init; } = "$";
    // public string OutputPath { get; init; } = "$";

    // Entity Framework constructor
    private PassStep(
        Guid id,
        string key,
        string name,
        int orgId,
        StepType type,
        string? nextStepKey,
        StepStatus status
    ) : base(id, key, name, orgId, type, nextStepKey, status) {}

    public PassStep(Guid id, int orgId, string key, PassStepSpec step)
    : base(id, orgId, key, step) {}

    public override bool IsSatisfyingRequirements() => true;

    public (ExecutionCommand, string?) Tick(PassStepSpec spec) {
        _Tick(spec);
        if (IsSatisfyingRequirements()) {
            End(StepStatus.Succeeded);
            var command = spec.IsTerminal ? ExecutionCommand.Succeed : ExecutionCommand.Continue;
            return (command, NextStepKey);
        }
        else return (ExecutionCommand.Hold, null);
    }
}

public class PromptStep : Step {
    // public string InputPath { get; init; } = "$";
    // public JsonObject? Parameters { get; init; }
    // public JsonObject? Return { get; init; }
    // public string ReturnPath { get; init; } = "$";
    // public string OutputPath { get; init; } = "$";

    // Entity Framework constructor
    private PromptStep(
        Guid id,
        string key,
        string name,
        int orgId,
        StepType type,
        string? nextStepKey,
        StepStatus status
    ) : base(id, key, name, orgId, type, nextStepKey, status) {}

    public PromptStep(Guid id, int orgId, string key, PromptStepSpec spec, List<Prompt> prompts)
        : base(id, orgId, key, spec)
    {
        prompts.ForEach(p => p.Step = this);
        Prompts = prompts;
    }

    public override bool IsSatisfyingRequirements() =>
        IsSatisfyingPrompts();

    public (ExecutionCommand, string?) Tick(PromptStepSpec spec) {
        _Tick(spec);

        if (IsSatisfyingRequirements()) {
            End(StepStatus.Succeeded);
            var command = spec.IsTerminal ? ExecutionCommand.Succeed : ExecutionCommand.Continue;
            return (command, NextStepKey);
        }
        else return (ExecutionCommand.Hold, null);
    }
}

public class TaskStep : Step {
    public bool IsComplete { get; private set; }
    // Entity Framework constructor
    private TaskStep(
        Guid id,
        string key,
        string name,
        int orgId,
        StepType type,
        string? nextStepKey,
        StepStatus status
    ) : base(id, key, name, orgId, type, nextStepKey, status) {}

    public TaskStep(Guid id, int orgId, string key, TaskStepSpec spec)
        : base(id, orgId, key, spec) {}

    public override bool IsSatisfyingRequirements() =>
        IsSatisfyingPrompts() && IsComplete;

    public (ExecutionCommand, string?) Tick(TaskStepSpec spec) {
        _Tick(spec);
        if (IsSatisfyingRequirements()) {
            End(StepStatus.Succeeded);
            var command = spec.IsTerminal ? ExecutionCommand.Succeed : ExecutionCommand.Continue;
            return (command, NextStepKey);
        }
        else return (ExecutionCommand.Hold, null);
    }

    public void Complete() {
        IsComplete = true;
    }
}