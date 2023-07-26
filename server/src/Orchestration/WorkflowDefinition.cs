using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

using StepWise.Data.Models;

namespace StepWise.Server.Orchestration;


public class Workflow {
    public Guid
    Id { get; init; } = Guid.NewGuid();
    public int
    Revision { get; init; } = 0;
    public Organization?
    Org { get; init; }
    public required int
    OrgId { get; init; }
    public string?
    Name { get; set; }
    public required WorkflowDefinition
    Definition { get; set; }
}

public class WorkflowDefinition {
    public required string
    StartAt { get; set; }
    public Dictionary<string, AbstractStep>
    States { get; init; } = new();


    public static WorkflowDefinition FromJsonElement(JsonElement element) =>
        JsonSerializer.Deserialize<WorkflowDefinition>(element, JsonSettings.JsonOptions)
        ?? throw new ArgumentException("Unable to deserialize workflow definition!");

    public string ToJson() => JsonSerializer.Serialize(this, JsonSettings.JsonOptions);
    public static WorkflowDefinition FromJson(string json) =>
        JsonSerializer.Deserialize<WorkflowDefinition>(json, JsonSettings.JsonOptions)
        ?? throw new ArgumentException("Unable to deserialize workflow definition!");

}

public enum StepType {
    Task = 0,
    Prompt = 1,
    Pass = 2,
    Success = 3,
    Fail = 4,
}

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(PromptStep), typeDiscriminator: nameof(StepType.Prompt))]
[JsonDerivedType(typeof(TaskStep), typeDiscriminator: nameof(StepType.Task))]
[JsonDerivedType(typeof(PassStep), typeDiscriminator: nameof(StepType.Pass))]
public abstract class AbstractStep {
    [JsonIgnore]
    public abstract StepType Type { get; }
    public Guid Id { get; init; } = Guid.NewGuid();
    public string? Comment { get; init; }
    public abstract string? Next { get; init; }
    public abstract bool IsTerminal { get; }
    public Dictionary<string, Prompt> Prompts { get; init; } = new();
}

public class TaskStep : AbstractStep {
    [JsonIgnore]
    public override StepType Type { get; } = StepType.Task;
    public override string? Next { get; init; }
    public bool End { get; init; } = false;

    public override bool IsTerminal => End;

    public TaskStep() {}
}

public class PassStep : AbstractStep {
    [JsonIgnore]
    public override StepType Type { get; } = StepType.Pass;
    public override string? Next { get; init; }
    public bool End { get; init; } = false;

    public override bool IsTerminal => End;
}

public class FailStep : AbstractStep {
    [JsonIgnore]
    public override StepType Type { get; } = StepType.Fail;
    public override string? Next { get; init; } = null;

    public override bool IsTerminal => true;
}

public class PromptStep : AbstractStep {
    [JsonIgnore]
    public override StepType Type { get; } = StepType.Prompt;
    public override string? Next { get; init; }
    public bool End { get; init; } = false;

    public override bool IsTerminal => End;
}

public enum PromptMode {
    UiOnly = 0,
    ApiOnly = 1,
    ApiAndUi = 2,
}

public enum PromptType {
    Boolean = 0,
    Text = 1,
    Doc = 2,
    Number = 3,
    Date = 4,
    File = 5,
    Approval = 6,
}

public interface IPrompt<T> {
    public PromptType
    Type { get; }
    public PromptMode
    Mode { get; init; }
    public string?
    Label { get; init; }
    public string?
    Description { get; init; }
    public T Default { get; init; }
}


[JsonPolymorphic(TypeDiscriminatorPropertyName = "type", UnknownDerivedTypeHandling = JsonUnknownDerivedTypeHandling.FailSerialization)]
[JsonDerivedType(typeof(BooleanPrompt), typeDiscriminator: nameof(PromptType.Boolean))]
[JsonDerivedType(typeof(TextPrompt), typeDiscriminator: nameof(PromptType.Text))]
[JsonDerivedType(typeof(ApprovalPrompt), typeDiscriminator: nameof(PromptType.Approval))]
public abstract class Prompt {
    [JsonIgnore]
    public abstract PromptType
    Type { get; }
    public virtual PromptMode
    Mode { get; init; } = PromptMode.ApiAndUi;
    public virtual string?
    Label { get; init; }
    public virtual string?
    Description { get; init; }

    protected object? _default { get; set; }
}

public abstract class Prompt<TDefault> : Prompt {
    public virtual TDefault?
    Default {
        get => (TDefault?)_default;
        init => _default = value;
    }
}

public class BooleanPrompt : Prompt<bool?>, IPrompt<bool?> {
    [JsonIgnore]
    public override PromptType Type { get; } = PromptType.Boolean;

    bool? IPrompt<bool?>.Default {
        get => (bool?)_default;
        init => _default = value;
    }
}

public class TextPrompt : Prompt<string?>, IPrompt<string?> {
    [JsonIgnore]
    public override PromptType Type { get; } = PromptType.Text;
}

public class ApprovalPrompt : Prompt<bool?>, IPrompt<bool?> {
    [JsonIgnore]
    public override PromptType Type { get; } = PromptType.Approval;

    bool? IPrompt<bool?>.Default {
        get => (bool?)_default;
        init => _default = value;
    }
}