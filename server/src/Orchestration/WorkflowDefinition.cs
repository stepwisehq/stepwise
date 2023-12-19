using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Json.Path;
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

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(PromptStepSpec), typeDiscriminator: nameof(StepType.Prompt))]
[JsonDerivedType(typeof(TaskStepSpec), typeDiscriminator: nameof(StepType.Task))]
[JsonDerivedType(typeof(PassStepSpec), typeDiscriminator: nameof(StepType.Pass))]
public abstract class AbstractStepSpec {
    [JsonIgnore]
    public abstract StepType Type { get; }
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
    [JsonIgnore]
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
    [JsonIgnore]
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
    [JsonIgnore]
    public override StepType Type { get; } = StepType.Fail;
    public override string? Next { get; set; } = null;

    public override bool IsTerminal => true;
}

public class PromptStepSpec : AbstractStepSpec {
    [JsonIgnore]
    public override StepType Type { get; } = StepType.Prompt;
    public override string? Next { get; set; }
    public bool End { get; init; } = false;
    public Dictionary<string, PromptSpec> Prompts { get; init; } = new();

    public string InputPath { get; init; } = "$";
    public JsonObject? Parameters { get; init; }
    public JsonObject? Return { get; init; }
    public string ReturnPath { get; init; } = "$";
    public string OutputPath { get; init; } = "$";

    public override bool IsTerminal => End;
}

public class GroupStepSpec : AbstractStepSpec {
    [JsonIgnore]
    public override StepType Type { get; } = StepType.Group;
    public override string? Next { get; set; }
    public bool End { get; init; } = false;

    public required string?
    StartAt { get; set; }
    public Dictionary<string, AbstractStepSpec>
    Steps { get; init; } = new();

    public override bool IsTerminal => End;
}

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type", UnknownDerivedTypeHandling = JsonUnknownDerivedTypeHandling.FailSerialization)]
[JsonDerivedType(typeof(BooleanPromptSpec), typeDiscriminator: nameof(PromptType.Boolean))]
[JsonDerivedType(typeof(TextPromptSpec), typeDiscriminator: nameof(PromptType.Text))]
[JsonDerivedType(typeof(ApprovalPromptSpec), typeDiscriminator: nameof(PromptType.Approval))]
[JsonDerivedType(typeof(AckPromptSpec), typeDiscriminator: nameof(PromptType.Ack))]
public abstract class PromptSpec {
    [JsonIgnore]
    public abstract PromptType
    Type { get; }
    public virtual string?
    Name { get; init; }
    public virtual PromptMode
    Mode { get; init; } = PromptMode.ApiAndUi;
    public virtual string?
    Description { get; init; }

    protected object? _default { get; set; }
}

public abstract class PromptSpec<TDefault> : PromptSpec {
    public virtual TDefault?
    Default {
        get => (TDefault?)_default;
        init => _default = value;
    }
}

public class BooleanPromptSpec : PromptSpec<bool?>, IPrompt<bool?> {
    [JsonIgnore]
    public override PromptType Type { get; } = PromptType.Boolean;

    bool? IPrompt<bool?>.Default {
        get => (bool?)_default;
        init => _default = value;
    }
}

public class TextPromptSpec : PromptSpec<string?>, IPrompt<string?> {
    [JsonIgnore]
    public override PromptType Type { get; } = PromptType.Text;
}

public class ApprovalPromptSpec : PromptSpec<bool?>, IPrompt<bool?> {
    [JsonIgnore]
    public override PromptType Type { get; } = PromptType.Approval;

    public List<string> Users { get; init; } = new();
    public List<string> Groups { get; init; } = new();
}

public class AckPromptSpec : PromptSpec<bool?>, IPrompt<bool?> {
    [JsonIgnore]
    public override PromptType Type { get; } = PromptType.Ack;
}


public static class WorkFlowExtensions {
    public static WorkflowInfo Info(this WorkflowSpec wf) {
        var info = new WorkflowInfo();

        foreach (var step in wf.Steps.Values) {
            if (step is PromptStepSpec stepSpec) {
                foreach (var prompt in stepSpec.Prompts.Values) {
                    if (prompt is ApprovalPromptSpec approval) {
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