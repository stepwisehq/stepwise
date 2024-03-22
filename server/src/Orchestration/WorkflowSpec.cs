using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Nodes;
using Json.Path;
using PolyJson;


namespace StepWise.Orchestration;


public class WorkflowSpec {
    public required string?
    StartAt { get; set; }
    public List<AbstractStepSpec>
    Steps { get; init; } = [];

    public AbstractStepSpec? Step(string name) => Steps.Find(s => s.Name == name);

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

    public JsonNode? SelectInput(JsonNode? input) {
        var inputPath = JsonPath.Parse(InputPath ?? "$");
        var inputMatches = inputPath.Evaluate(input).Matches;

        return inputMatches switch {
            null => throw new Exception($"Input path should always compile to JsonPath"),
            {Count: 0} => null,
            {Count: 1} => input = inputMatches[0].Value,
            {Count: >1} => inputMatches?.Select(m => m.Value).ToJsonArray()
        };
    }
}

public interface IOutputRenderer {
    public JsonObject? Return { get; init; }
    public string ReturnPath { get; init; }
    public string OutputPath { get; init; }

    // public JsonNode? SelectOutput(JsonNode? input, JsonNode? result) {

    // }
}

[PolyJsonConverter("type")]
[PolyJsonConverter.SubType(typeof(InputStepSpec), nameof(StepType.Input))]
[PolyJsonConverter.SubType(typeof(TaskStepSpec), nameof(StepType.Task))]
[PolyJsonConverter.SubType(typeof(PassStepSpec), nameof(StepType.Pass))]
public abstract class AbstractStepSpec {
    [Required] public abstract StepType Type { get; }
    [Required] public required string Name { get; init; }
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
    public JsonNode? ToJsonNode() => JsonSerializer.SerializeToNode(this, JsonSettings.JsonOptions);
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
    public List<InputSpec> Inputs { get; init; } = [];

    public string InputPath { get; init; } = "$";
    public JsonObject? Parameters { get; init; }
    public JsonObject? Return { get; init; }
    public string ReturnPath { get; init; } = "$";
    public string OutputPath { get; init; } = "$";

    public ReviewSpec? Review { get; init; }

    public override bool IsTerminal => End;
}

public class ReviewSpec {
    public List<string> Users { get; init; } = [];
    public List<string> Groups { get; init; } = [];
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
public abstract class InputSpec {
    [Required] public abstract InputType
    Type { get; }
    [Required] public required virtual string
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

public static class WorkFlowExtensions {
    public static WorkflowInfo Info(this WorkflowSpec wf) {
        var info = new WorkflowInfo();

        List<string> users = [];
        List<string> groups = [];

        foreach (var step in wf.Steps) {
            if (step is InputStepSpec stepSpec) {
                users.AddRange(stepSpec.Review?.Users ?? []);
                groups.AddRange(stepSpec.Review?.Groups ?? []);
            }
        }

        info.Users.AddRange(users.Distinct());
        info.Groups.AddRange(groups.Distinct());

        return info;
    }
}

public record WorkflowInfo {
    public List<string> Users { get; init; } = [];
    public List<string> Groups { get; init; } = [];
    public List<string> Secrets { get; init; } = [];
    public List<string> Variables { get; init; } = [];
}

public static class AbstractStepSpecExtensions {
    public static JsonNode? RenderInput(this AbstractStepSpec spec, JsonNode? input, TemplateContextSet ctx) {
        if (spec is not IInputRenderer iSpec) return input;

        var renderer = new StepRenderer {
            InputPath = JsonPath.Parse(iSpec.InputPath),
            Parameters = iSpec.Parameters
        };

        return renderer.RenderInput(input, ctx);
    }

    public static JsonNode? RenderOutput(this AbstractStepSpec spec, JsonNode? input, JsonNode? result, TemplateContextSet ctx) {
        if (spec is not IOutputRenderer oSpec) return result;

        if (spec is PassStepSpec passSpec) {
            // input = passSpec.Parameters ?? input;
            result = passSpec.Result ?? result;
        }

        var renderer = new StepRenderer {
            Return = oSpec.Return,
            ReturnPath = JsonPath.Parse(oSpec.ReturnPath),
            OutputPath = JsonPath.Parse(oSpec.OutputPath)
        };

        return renderer.RenderOutput(input, result, ctx);
    }
}