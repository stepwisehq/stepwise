namespace StepWise.Orchestration;

public abstract class Step {
    public Guid Id { get; protected set; } = Guid.NewGuid();
    public StepType Type { get; private set; }
    public string Name { get; protected set; }
    public int OrgId { get; protected set; }
    public StepStatus Status { get; protected set; } = StepStatus.Pending;
    public string? Error { get; protected set; }
    public string? ErrorCause { get; protected set; }
    public List<Input> Inputs { get; protected set; } = [];
    public Run? Run { get; private set; }
    public Guid RunId { get; private set; }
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
    protected Step() {}

    public Step(Guid id, int orgId, AbstractStepSpec spec)
        : this(orgId, spec)
    {
        Id = id;
    }

    public Step(int orgId, AbstractStepSpec spec) {
        OrgId = orgId;
        Name = spec.Name;
        Type = spec.Type;
        Spec = spec;
        NextStepKey = spec.Next;
    }

    public abstract bool IsSatisfyingRequirements();
    // protected abstract (ExecutionCommand, string?) _Tick(AbstractStepSpec spec);

    protected (RunCommand, string?) _Tick() {
        if (Status == StepStatus.Pending) {
            Status = StepStatus.Running;
            StartedAt = DateTime.UtcNow;
        }

        return (RunCommand.Continue, null);
    }

    public void Respond(Guid responseId, object? value, bool replace = false) {
        var response = Inputs.Find(r => r.Id == responseId);
        if (response is null) throw new Exception("Response not found!");
        Respond(response.Key, value);
    }

    public virtual void Start() {
        if (Status == StepStatus.Pending) {
            Status = StepStatus.Running;
            StartedAt = DateTime.UtcNow;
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
