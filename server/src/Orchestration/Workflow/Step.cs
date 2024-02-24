namespace StepWise.Orchestration;

public abstract class Step {
    public Guid Id { get; protected set; } = Guid.NewGuid();
    public StepType Type { get; private set; }
    public string Key { get; init; }
    public string? Name { get; protected set; }
    public int OrgId { get; protected set; }
    public StepStatus Status { get; protected set; } = StepStatus.Pending;
    public string? Error { get; protected set; }
    public string? ErrorCause { get; protected set; }
    public List<Input> Inputs { get; protected set; } = new();
    public Execution? Execution { get; private set; }
    public Guid ExecutionId { get; private set; }
    public string? NextStepKey { get; private set; }
    public bool IsTerminal { get; private set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? FinishedAt { get; set; }
    public TimeSpan? Duration { get; set; }

    public AbstractStepSpec
    Spec { get; set; } = null!;

    // public List<Guid>
    // ReferencedUsers { get; set; } = [];
    // public List<Guid>
    // ReferencedGroups { get; set; } = [];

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

    public bool IsSatisfyingInputs() =>
        Inputs.Count == 0 || Inputs.All(r => r.IsSatisfied);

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
        var response = Inputs.Find(r => r.Id == responseId);
        if (response is null) throw new Exception("Response not found!");
        Respond(response.Key, value);
    }

    public void Respond(Response resp) {
        var input = Inputs.Find(r => r.Key == resp.InputKey)
        ?? throw new Exception("Input not found!");

        // if (prompt.IsSatisfied) return;

        switch ((input, resp)) {
            case (AckInput ack, AckResponse ackResp):
                ack.Respond(ackResp); break;
            case (ApprovalInput approval, ApprovalResponse appResp):
                approval.Respond(appResp); break;
            default:
                throw new Exception($"Unknown input and response pair!");
        }
    }

    public virtual void Stop() {
        if (Status is StepStatus.Running) Status = StepStatus.Failed;
    }

    public void Respond(string key, object? value, bool replace = false) {
        var oldResp = Inputs.Find(r => r.Key == key)
        ?? throw new Exception("Input not found!");

        if (oldResp.IsSatisfied && !replace) return;
        // oldResp.SetValue(value);
    }

    public void End(StepStatus status) {
        Status = status;
        FinishedAt = DateTime.UtcNow;
        Duration = FinishedAt - StartedAt;
    }
}
