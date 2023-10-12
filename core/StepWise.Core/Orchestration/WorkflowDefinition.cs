using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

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
    public required WorkflowDefinition
    Definition { get; set; }

    public DateTime
    CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime?
    UpdatedAt { get; set; }
}



public class WorkflowDefinition {
    public required string?
    StartAt { get; set; }
    public Dictionary<string, AbstractStep>
    Steps { get; init; } = new();

    public static WorkflowDefinition FromJsonElement(JsonElement element) =>
        JsonSerializer.Deserialize<WorkflowDefinition>(element, JsonSettings.JsonOptions)
        ?? throw new ArgumentException("Unable to deserialize workflow definition!");

    public string ToJson() => JsonSerializer.Serialize(this, JsonSettings.JsonOptions);
    public static WorkflowDefinition FromJson(string json) =>
        JsonSerializer.Deserialize<WorkflowDefinition>(json, JsonSettings.JsonOptions)
        ?? throw new ArgumentException("Unable to deserialize workflow definition!");

}

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(PromptStep), typeDiscriminator: nameof(StepType.Prompt))]
[JsonDerivedType(typeof(TaskStep), typeDiscriminator: nameof(StepType.Task))]
[JsonDerivedType(typeof(PassStep), typeDiscriminator: nameof(StepType.Pass))]
public abstract class AbstractStep {
    [JsonIgnore]
    public abstract StepType Type { get; }
    public Guid Id { get; init; } = Guid.NewGuid();
    public string? Name { get; init; }
    public string? Comment { get; init; }
    public abstract string? Next { get; set; }
    public abstract bool IsTerminal { get; }

    public static AbstractStep FromJson(JsonNode json) =>
        JsonSerializer.Deserialize<AbstractStep>(json, JsonSettings.JsonOptions)
        ?? throw new ArgumentException("Unable to deserialize workflow definition!");
}

public class TaskStep : AbstractStep {
    [JsonIgnore]
    public override StepType Type { get; } = StepType.Task;
    public override string? Next { get; set; }
    public bool End { get; init; } = false;
    public JsonObject? Parameters { get; init; }

    public override bool IsTerminal => End;

    public TaskStep() {}
}

public class PassStep : AbstractStep {
    [JsonIgnore]
    public override StepType Type { get; } = StepType.Pass;
    public override string? Next { get; set; }
    public bool End { get; init; } = false;

    public JsonElement? Result { get; init; }

    public override bool IsTerminal => End;
}

public class FailStep : AbstractStep {
    [JsonIgnore]
    public override StepType Type { get; } = StepType.Fail;
    public override string? Next { get; set; } = null;

    public override bool IsTerminal => true;
}

public class PromptStep : AbstractStep {
    [JsonIgnore]
    public override StepType Type { get; } = StepType.Prompt;
    public override string? Next { get; set; }
    public bool End { get; init; } = false;
    public Dictionary<string, Prompt> Prompts { get; init; } = new();

    public override bool IsTerminal => End;
}

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type", UnknownDerivedTypeHandling = JsonUnknownDerivedTypeHandling.FailSerialization)]
[JsonDerivedType(typeof(BooleanPrompt), typeDiscriminator: nameof(PromptType.Boolean))]
[JsonDerivedType(typeof(TextPrompt), typeDiscriminator: nameof(PromptType.Text))]
[JsonDerivedType(typeof(ApprovalPrompt), typeDiscriminator: nameof(PromptType.Approval))]
[JsonDerivedType(typeof(AckPrompt), typeDiscriminator: nameof(PromptType.Ack))]
public abstract class Prompt {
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

public class AckPrompt : Prompt<bool?>, IPrompt<bool?> {
    [JsonIgnore]
    public override PromptType Type { get; } = PromptType.Ack;

    bool? IPrompt<bool?>.Default {
        get => (bool?)_default;
        init => _default = value;
    }
}