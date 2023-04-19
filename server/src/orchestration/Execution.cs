using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.ClearScript.Util.Web;


namespace StepWise.Server.Orchestration;


public enum ExecutionCommand {
    Hold = 0,
    Continue = 1,
    Error = 2,
    Succeed = 3,
    Fail = 4,
}

// RUNNING | SUCCEEDED | FAILED | TIMED_OUT | ABORTED
public enum ExecutionStatus {
    Running = 0,
    Succeeded = 1,
    Failed = 2,
    TimedOut = 3,
    Aborted = 4,
}

public readonly record struct BreakPointRecord(string State, ExecutionStateStatus Status);

public class BreakPoint {
    public ulong Id { get; init; }
    public required string State { get; init; }
    public ExecutionStateStatus Status { get; init; } = ExecutionStateStatus.Pending;
}

public class Execution {
    public ulong
    Id { get; set; }
    public int
    OrgId { get; }
    public ExecutionStatus
    Status { get; private set; } = ExecutionStatus.Running;
    public Workflow
    Workflow { get; }
    public string
    CurrentState { get; private set; }
    public List<ExecutionState>
    ExecutionStates {
        get => _executionStates;
        init {
            _executionStates = value;
            value.ForEach(e => ExecutionStatesByName.Add(e.Name, e));
        }
    }
    public Dictionary<string, ExecutionState>
    ExecutionStatesByName { get; } = new();
    public List<BreakPoint>
    BreakPoints {
        get => _breakPointsByState.Select(bp => new BreakPoint() {State = bp.State, Status = bp.Status}).ToList();
        private set {
            value.ForEach(b => _breakPointsByState.Add(new(b.State, b.Status)));
        }
    }

    private readonly List<ExecutionState>
    _executionStates = new();
    private readonly HashSet<BreakPointRecord>
    _breakPointsByState = new();


    public Execution(int orgId, Workflow workflow) :
        this(orgId, workflow, new List<BreakPoint>()) {}

    public Execution(int orgId, Workflow workflow, List<BreakPoint> breakpoints) {
        OrgId = orgId;
        Workflow = workflow;
        CurrentState = Workflow.StartAt;
        BreakPoints = breakpoints;

        var executionStates = Workflow.States.Select(k => new ExecutionState(
            name: k.Key,
            orgId: OrgId,
            state: k.Value,
            breakpoints: _breakPointsByState
        )).ToList();

        ExecutionStates = executionStates;
    }


    public void Run() {
        while (Tick()) {}
    }

    public bool Tick() {
        if (!Workflow.States.TryGetValue(CurrentState, out var state))
            throw new Exception($"State {CurrentState} not found in state definition!");

        if (!ExecutionStatesByName.TryGetValue(CurrentState, out var ex)) {
            throw new Exception($"ExecutionState missing for {CurrentState}!");
        }

        var result = ex.Tick(state);

        return result switch {
            (ExecutionCommand.Continue, not null) => Continue(result.Item2),
            (ExecutionCommand.Hold, _) => Hold(),
            (ExecutionCommand.Succeed, _) => Succeed(),
            (ExecutionCommand.Error, _) => Error(),
            (ExecutionCommand.Fail, _) => Fail(),
            _ => throw new Exception("Unsupported state")
        };
    }

    public void Respond(string state, string name, object value) {
        if (!ExecutionStatesByName.TryGetValue(state, out var exState)) throw new Exception($"State {state} not found!");

        exState.Respond(name, value);

    }

    private bool Continue(string next) {
        CurrentState = next;
        return true;
    }

    private static bool Hold() => false;

    private bool Succeed() {
        Status = ExecutionStatus.Succeeded;
        return false;
    }

    private bool Error() {
        Status = ExecutionStatus.Failed;
        return false;
    }

    private bool Fail() {
        Status = ExecutionStatus.Failed;
        return false;
    }

    public void RemoveBreakpoint(BreakPointRecord bp) {
        _breakPointsByState.Remove(bp);
    }
}


public enum ExecutionStateStatus {
    Pending = 0,
    Running = 1,
    Succeeded = 2,
    Failed = 3,
}

public abstract class ExecutionResponse {
    public ulong
    Id { get; init; }
    public abstract PromptType
    Type { get; }
    public required string
    Name { get; init; }
    public ulong
    ExecutionStateId { get; init; }
    public required ExecutionState
    ExecutionState { get; init; }
    public bool
    IsSatisfied { get; protected set; }

    public abstract void SetValue(object value);
}

public abstract class ExecutionResponse<TValue>: ExecutionResponse {
    public abstract TValue? Value { get; set; }
}

public class ExecutionResponseBool : ExecutionResponse<bool?> {
    public override PromptType
    Type => PromptType.Boolean;
    public override bool? Value { get; set; }

    public override void SetValue(object value) {
        if (value is not bool b) throw new ArgumentException("Value must be bool");
        Value = b;
        IsSatisfied = true;
    }
}

public class ExecutionResponseText : ExecutionResponse<string?> {
    public override PromptType
    Type => PromptType.Text;
    public override string? Value { get; set; }

    public override void SetValue(object value) {
        if (value is not string s) throw new ArgumentException("Value must be bool");
        Value = s;
        IsSatisfied = true;
    }
}

public class ExecutionResponseNumber : ExecutionResponse<double?> {
    public override PromptType
    Type => PromptType.Number;
    public override double? Value { get; set; }

    public override void SetValue(object value) {
        if (value is not double s) throw new ArgumentException("Value must be bool");
        Value = s;
        IsSatisfied = true;
    }
}

public class ExecutionState {
    public ulong
    Id { get; private set; }
    public string
    Name { get; private set; }
    public int
    OrgId { get; private set; }
    public ExecutionStateStatus
    Status { get; private set; } = ExecutionStateStatus.Pending;
    public AbstractState
    State { get; private set; }
    public HashSet<BreakPointRecord>
    BreakPoints { get; private set; }
    public List<ExecutionResponse>
    Responses { get; private set; } = new();
    // public Dictionary<string, ExecutionPrompt<object>>
    // ExecutionPrompts { get; init; } = new();

    public ExecutionState(int orgId, string name, AbstractState state, HashSet<BreakPointRecord> breakpoints) {
        OrgId = orgId;
        Name = name;
        State = state;
        BreakPoints = breakpoints;

        List<ExecutionResponse> responses = state.Prompts.Select(k => {
            var name = k.Key;
            var prompt = k.Value;
            ExecutionResponse response = prompt switch {
                BooleanPrompt => new ExecutionResponseBool() { Name = name, ExecutionState = this},
                TextPrompt => new ExecutionResponseText() { Name = name, ExecutionState = this},
                _ => throw new ArgumentException("Unsupported")
            };
            return response;
        }).ToList();

        Responses = responses;
    }

    public (ExecutionCommand, string?) Tick(AbstractState state) {
        if (BreakPoints.Contains(new(Name, Status)))
            return (ExecutionCommand.Hold, null);

        if (!IsSatisfyingPrompts())
            return (ExecutionCommand.Hold, null);

        Status = ExecutionStateStatus.Succeeded;

        var command = State.IsTerminal ? ExecutionCommand.Hold : ExecutionCommand.Continue;

        return (command, state.Next);
    }

    public bool IsSatisfyingPrompts() {
        return Responses.Count == 0 || Responses.All(r => r.IsSatisfied);
    }

    public void Respond(string name, object value, bool replace = false) {
        ExecutionResponse? oldResp = Responses.Find(r => r.Name == name);
        if (oldResp is null) throw new Exception("Response not found!");

        if (oldResp.IsSatisfied && !replace) return;
        oldResp.SetValue(value);
    }
}