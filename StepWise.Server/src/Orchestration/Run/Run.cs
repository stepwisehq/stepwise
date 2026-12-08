using System.Text.Json;
using System.Text.Json.Nodes;
using StepWise.Data.Models;
using StepWise.Data.Models.Interceptors;
using StepWise.Execution;

namespace StepWise.Orchestration;


public enum RunCommand {
    Hold = 0,
    Continue = 1,
    Error = 2,
    Succeed = 3,
    Fail = 4,
}


public record Command {
    public static Continue Continue(string? next, JsonNode? result) => new Continue(next, result);
    public static Hold Hold() => new Hold();
    public static Error Error() => new Error();
    public static Succeed Succeed(JsonNode? output) => new Succeed(output);
    public static Fail Fail() => new Fail();
}

public record Continue(string Next, JsonNode? output) : Command {}
public record Hold : Command {}
public record Error : Command {}
public record Succeed(JsonNode? output) : Command {}
public record Fail : Command {}

public class BreakPoint {
    public required string Step { get; init; }
    public StepStatus Status { get; init; } = StepStatus.Pending;
}

public class Run : IHasInit {
    public Guid
    Id { get; init; } = Guid.CreateVersion7();
    public int
    OrgId { get; private set; }
    public RunStatus
    Status { get; private set; } = RunStatus.Running;
    public WorkflowRevision
    Workflow { get; init; } = null!;

    public ApplicationUser?
    Author { get; init; }
    public Guid
    AuthorId { get; init; }

    public Step?
    CurrentStep { get => _currentStep; private set { CurrentStepId = value?.Id; _currentStep = value; } }
    private Step? _currentStep;
    public Guid?
    CurrentStepId { get; private set; }

    public List<Step>
    Steps { get; init; } = new();
    public Dictionary<string, Step>
    StepsByKey { get; } = new();

    public List<RunData>
    Data { get; init; } = new();

    public DateTime
    CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime?
    UpdatedAt { get; set; }

    public DateTime?
    StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime?
    FinishedAt { get; set; }
    public TimeSpan?
    Duration { get; set; }

    private RunReport
    _report { get; set; } = new();

    // Entity Framework constructor
    private Run(
        Guid id,
        int orgId,
        RunStatus status)
    {
        Id = id;
        OrgId = orgId;
        Status = status;
    }

    public Run(WorkflowRevision workflow) {
        OrgId = workflow.OrgId;
        Workflow = workflow;
    }

    public Run(WorkflowRevision workflow, List<Step> steps) {
        OrgId = workflow.OrgId;
        Workflow = workflow;
        Steps = steps;
        Init();
    }

    public void Init() {
        Steps.ForEach(s => {
            StepsByKey[s.Key] = s;
            s.Spec = Workflow.Definition.Steps[s.Key];
        });
        CurrentStep = Steps.Find(s => s.Id == CurrentStepId);
    }

    public async Task<RunReport> Execute(RunEnvironment env) {
        while (await Tick(env)) {}
        return _report;
    }

    public async Task<bool> Tick(RunEnvironment env) {
        if (Status != RunStatus.Running) return false;
        if (CurrentStep is null) return _processCommand(Command.Continue(Workflow.Definition.StartAt, null));

        if (!Workflow.Definition.Steps.TryGetValue(CurrentStep!.Key, out var spec))
            throw new Exception($"State {CurrentStep} not found in state definition!");

        if (!StepsByKey.TryGetValue(CurrentStep!.Key, out var step)) {
            throw new Exception($"RunState missing for {CurrentStep}!");
        }

        var stepData = Data.Find(d => d.InputStepId == step.Id);
        JsonNode? input = stepData?.Data is null ? null : JsonSerializer.Deserialize<JsonNode?>(stepData.Data);

        var info = TemplateParser.Parse(spec.ToJsonNode());
        var secrets = await env.SecretResolver.Fetch(info.Secrets.ToList());
        var runContext = this.GetContextSet(secrets);

        var tickContext = new TickContext {
            Context = runContext,
            Input = input
        };

        var result = (step, spec) switch {
            (PassStep passStep, PassStepSpec passSpec) => passStep.Tick(input, runContext),
            (InputStep inputStep, InputStepSpec inputSpec) => inputStep.Tick(input, runContext),
            (TaskStep taskStep, TaskStepSpec taskSpec) => taskStep.Tick(input, runContext),
            _ => throw new Exception($"Could not tick {step.Type} step with {spec.Type} spec.")
        };

        return _processCommand(result);
    }

    private bool _processCommand(Command cmd) {
        return cmd switch {
            Continue cont => _Continue(cont),
            Hold => _Hold(),
            Succeed succ => _Succeed(succ),
            Error => _Error(),
            Fail => _Fail(),
            _ => throw new Exception($"Unsupported state {cmd}")
        };
    }

    public string? ErrorCode { get; private set; }
    public string? ErrorCause { get; private set; }

    public void FailEngine(string cause) => MarkFailed("StepWise.WorkflowEngineFailure", cause);

    public void MarkFailed(string error, string cause) {
        ErrorCode = error;
        ErrorCause = cause;
        _Error();
    }

    public bool Stop() {
        if (Status != RunStatus.Running) return false;
        Steps.ForEach(s => s.Stop());
        return _Error();
    }

    public void Respond(Guid stateId, Guid responseId, object value) {
        var step = Steps.Find(e => e.Id == stateId)
        ?? throw new Exception($"State with Id {stateId} not found!");
        step.Respond(responseId, value);
    }

    public Run HandleTaskResult(string stepKey, ITaskResult result) {
        if (!StepsByKey.TryGetValue(stepKey, out var step)) throw new Exception($"State {stepKey} not found!");
        if (step is not TaskStep task) throw new Exception($"Step {stepKey} is not a task!");

        task.HandleResult(result);

        return this;
    }

    public Run Review(Review review) {
        if (!StepsByKey.TryGetValue(review.StepKey, out var exState)) throw new Exception($"State {review.StepKey} not found!");
        if (exState is not InputStep input) throw new Exception($"State {review.StepKey} is not an input step!");
        input.Review(review);
        return this;
    }

    public Run Respond(Response resp) {
        if (!StepsByKey.TryGetValue(resp.StepKey, out var exState)) throw new Exception($"State {resp.StepKey} not found!");
        if (exState is not InputStep input) throw new Exception($"State {resp.StepKey} is not an input step!");
        input.Respond(resp);
        return this;
    }

    public Run Respond(string state, string key, object? value) {
        if (!StepsByKey.TryGetValue(state, out var exState)) throw new Exception($"State {state} not found!");
        exState.Respond(key, value);
        return this;
    }

    public Run CompleteTask(string state) {
        if (!StepsByKey.TryGetValue(state, out var exState)) throw new Exception($"State {state} not found!");

        if (exState is TaskStep task) {
            task.Complete();
        }
        else throw new Exception($"State {state} is not a task!");
        return this;
    }

    private bool _Continue(Continue cont) {
        var outputId = CurrentStep?.Id;
        var nextStep = Steps.Find(s => s.Key == cont.Next);
        nextStep!.Start();

        if (CurrentStep is TaskStep currTask) _report.CompletedTasks.Add(currTask);
        if (nextStep is TaskStep nextTask) _report.ScheduledTasks.Add(nextTask);

        CurrentStep = nextStep;
        var data = new RunData {
            Data = cont.output,
            Run = this,
            OutputStepId = outputId,
            InputStepId = CurrentStep!.Id
        };
        Data.Add(data);
        return true;
    }

    private static bool _Hold() => false;

    private bool _Succeed(Succeed succeed) {
        if (CurrentStep is TaskStep task) _report.CompletedTasks.Add(task);
        var outputData = new RunData {
            Run = this,
            Data = succeed.output,
            OutputStepId = CurrentStep?.Id
        };
        Data.Add(outputData);

        Status = RunStatus.Succeeded;
        FinishedAt = DateTime.UtcNow;
        Duration = FinishedAt - StartedAt;
        return false;
    }

    private bool _Error() {
        Status = RunStatus.Failed;
        FinishedAt = DateTime.UtcNow;
        Duration = FinishedAt - StartedAt;
        return false;
    }

    private bool _Fail() {
        if (CurrentStep is TaskStep task) _report.CompletedTasks.Add(task);
        Status = RunStatus.Failed;
        FinishedAt = DateTime.UtcNow;
        Duration = FinishedAt - StartedAt;
        return false;
    }
}


public record TickContext {
    public JsonNode? Input { get; set; }
    public required TemplateContextSet Context { get; set; }
}

public record RunReport {
    public List<TaskStep> ScheduledTasks { get; init; } = [];
    public List<TaskStep> CompletedTasks { get; init; } = [];
}