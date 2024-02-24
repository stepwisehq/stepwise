using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Json.Path;
using PolyJson;
using StepWise.Data.Models;

namespace StepWise.Orchestration;

public class Workflow {
    public Guid
    Id { get; init; } = Guid.NewGuid();
    public Organization?
    Org { get; init; }
    public required int
    OrgId { get; init; }
    public required Guid
    AuthorId { get; init; }
    public string?
    Name { get; set; }
    public List<WorkflowRevision>
    Revisions { get; init; } = new();

    public DateTime
    CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime?
    UpdatedAt { get; set; }
}

public class WorkflowRevision {
    public Workflow?
    Workflow { get; init; }
    public Guid
    WorkflowId { get; init; }
    public int
    Revision { get; init; } = 0;
    public Organization?
    Org { get; init; }
    public required int
    OrgId { get; init; }
    public required Guid
    AuthorId { get; init; }
    public string?
    Name { get; set; }
    public required WorkflowSpec
    Definition { get; set; }

    public DateTime
    CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime?
    UpdatedAt { get; set; }
}



public class WorkflowSpec {
    public required string?
    StartAt { get; set; }
    public Dictionary<string, AbstractStepSpec>
    Steps { get; init; } = new();

    public static WorkflowSpec FromJsonElement(JsonElement element) =>
        JsonSerializer.Deserialize<WorkflowSpec>(element, JsonSettings.JsonOptions)
        ?? throw new ArgumentException("Unable to deserialize workflow definition!");

    public string ToJson() => JsonSerializer.Serialize(this, JsonSettings.JsonOptions);
    public static WorkflowSpec FromJson(string json) =>
        JsonSerializer.Deserialize<WorkflowSpec>(json, JsonSettings.JsonOptions)
        ?? throw new ArgumentException("Unable to deserialize workflow definition!");

}

public interface IInputRenderer {
    public string InputPath { get; init; }
    public JsonObject? Parameters { get; init; }
}

public interface IOutputRenderer {
    public JsonObject? Return { get; init; }
    public string ReturnPath { get; init; }
    public string OutputPath { get; init; }
}

[PolyJsonConverter("type")]
[PolyJsonConverter.SubType(typeof(InputStepSpec), nameof(StepType.Input))]
[PolyJsonConverter.SubType(typeof(TaskStepSpec), nameof(StepType.Task))]
[PolyJsonConverter.SubType(typeof(PassStepSpec), nameof(StepType.Pass))]
public abstract class AbstractStepSpec {
    [Required] public abstract StepType Type { get; }
    public Guid Id { get; init; } = Guid.NewGuid();
    public string? Name { get; init; }
    public string? Comment { get; init; }
    public abstract string? Next { get; set; }
    public abstract bool IsTerminal { get; }

    public static AbstractStepSpec FromJson(string json) =>
        JsonSerializer.Deserialize<AbstractStepSpec>(json, JsonSettings.JsonOptions)
        ?? throw new ArgumentException("Unable to deserialize workflow definition!");

    public static AbstractStepSpec FromJson(JsonNode json) =>
        JsonSerializer.Deserialize<AbstractStepSpec>(json, JsonSettings.JsonOptions)
        ?? throw new ArgumentException("Unable to deserialize workflow definition!");

    public string ToJson() => JsonSerializer.Serialize(this, JsonSettings.JsonOptions);
}

public class TaskStepSpec : AbstractStepSpec, IInputRenderer, IOutputRenderer {
    public override StepType Type { get; } = StepType.Task;
    public required string Task { get; init; }
    public override string? Next { get; set; }
    public bool End { get; init; } = false;

    public string InputPath { get; init; } = "$";
    public JsonObject? Parameters { get; init; }
    public JsonNode? Result { get; init; }
    public JsonObject? Return { get; init; }
    public string ReturnPath { get; init; } = "$";
    public string OutputPath { get; init; } = "$";

    public override bool IsTerminal => End;
}

public class PassStepSpec : AbstractStepSpec, IInputRenderer, IOutputRenderer {
    public override StepType Type { get; } = StepType.Pass;
    public override string? Next { get; set; }
    public bool End { get; init; } = false;

    public string InputPath { get; init; } = "$";
    public JsonObject? Parameters { get; init; }
    public JsonNode? Result { get; init; }
    public JsonObject? Return { get; init; }
    public string ReturnPath { get; init; } = "$";
    public string OutputPath { get; init; } = "$";

    public override bool IsTerminal => End;
}

public class FailStepSpec : AbstractStepSpec {
    public override StepType Type { get; } = StepType.Fail;
    public override string? Next { get; set; } = null;

    public override bool IsTerminal => true;
}

public class InputStepSpec : AbstractStepSpec {
    public override StepType Type { get; } = StepType.Input;
    public override string? Next { get; set; }
    public bool End { get; init; } = false;
    public Dictionary<string, InputSpec> Inputs { get; init; } = new();

    public string InputPath { get; init; } = "$";
    public JsonObject? Parameters { get; init; }
    public JsonObject? Return { get; init; }
    public string ReturnPath { get; init; } = "$";
    public string OutputPath { get; init; } = "$";

    public override bool IsTerminal => End;
}

public class GroupStepSpec : AbstractStepSpec {
    public override StepType Type { get; } = StepType.Group;
    public override string? Next { get; set; }
    public bool End { get; init; } = false;

    public required string?
    StartAt { get; set; }
    public Dictionary<string, AbstractStepSpec>
    Steps { get; init; } = new();

    public override bool IsTerminal => End;
}

[PolyJsonConverter("type")]
[PolyJsonConverter.SubType(typeof(BooleanInputSpec), nameof(InputType.Boolean))]
[PolyJsonConverter.SubType(typeof(TextInputSpec), nameof(InputType.Text))]
[PolyJsonConverter.SubType(typeof(ApprovalInputSpec), nameof(InputType.Approval))]
[PolyJsonConverter.SubType(typeof(AckInputSpec), nameof(InputType.Ack))]
public abstract class InputSpec {
    [Required]
    public abstract InputType
    Type { get; }
    public virtual string?
    Name { get; init; }
    public virtual InputMode
    Mode { get; init; } = InputMode.ApiAndUi;
    public virtual string?
    Description { get; init; }

    protected object? _default { get; set; }
}

public abstract class InputSpec<TDefault> : InputSpec {
    public virtual TDefault?
    Default {
        get => (TDefault?)_default;
        init => _default = value;
    }
}

public class BooleanInputSpec : InputSpec<bool?>, IInput<bool?> {
    public override InputType Type { get; } = InputType.Boolean;

    bool? IInput<bool?>.Default {
        get => (bool?)_default;
        init => _default = value;
    }
}

public class TextInputSpec : InputSpec<string?>, IInput<string?> {
    public override InputType Type { get; } = InputType.Text;
}

public class ApprovalInputSpec : InputSpec<bool?>, IInput<bool?> {
    public override InputType Type { get; } = InputType.Approval;

    public List<string> Users { get; init; } = new();
    public List<string> Groups { get; init; } = new();
}

public class AckInputSpec : InputSpec<bool?>, IInput<bool?> {
    public override InputType Type { get; } = InputType.Ack;
}


public static class WorkFlowExtensions {
    public static WorkflowInfo Info(this WorkflowSpec wf) {
        var info = new WorkflowInfo();

        foreach (var step in wf.Steps.Values) {
            if (step is InputStepSpec stepSpec) {
                foreach (var input in stepSpec.Inputs.Values) {
                    if (input is ApprovalInputSpec approval) {
                        info.Users.AddRange(approval.Users);
                        info.Groups.AddRange(approval.Groups);
                    }
                }
            }
        }
        return info;
    }
}


public record WorkflowInfo {
    public List<string> Users { get; init; } = new();
    public List<string> Groups { get; init; } = new();
}


public static class AbstractStepSpecExtensions {
    public static JsonNode? RenderInput(this AbstractStepSpec spec, JsonNode? input) {
        if (spec is not IInputRenderer iSpec) return input;

        var renderer = new ContextRenderer {
            InputPath = JsonPath.Parse(iSpec.InputPath),
            Parameters = iSpec.Parameters
        };

        return renderer.RenderInput(input);
    }

    public static JsonNode? RenderOutput(this AbstractStepSpec spec, JsonNode? input, JsonNode? output) {
        if (spec is not IOutputRenderer oSpec) return output;

        if (spec is PassStepSpec passSpec) {
            input = passSpec.Parameters ?? input;
            output = passSpec.Result ?? input;
        }

        var renderer = new ContextRenderer {
            Return = oSpec.Return,
            ReturnPath = JsonPath.Parse(oSpec.ReturnPath),
            OutputPath = JsonPath.Parse(oSpec.OutputPath)
        };

        return renderer.RenderOutput(input, output);
    }
}