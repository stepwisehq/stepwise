using System.Text.Json.Nodes;
using StepWise.Data.Models;

namespace StepWise.Orchestration;


public interface IResponseRecord {}

public abstract class Input {
    public Guid
    Id { get; init; }
    public abstract InputType
    Type { get; }
    public required string
    Key { get; init; }
    public string?
    Name { get; init; }
    public Guid
    StepId { get; init; }
    public Step?
    Step { get; set; }
    public virtual bool
    IsSatisfied { get; protected set; }

    public virtual JsonObject GetResult() {
        var result = new JsonObject {
            ["type"] = Type.ToString(),
            ["responses"] = new JsonArray(),
        };

        return result;
    }
}

public abstract class Input<TValue>: Input {
    public abstract TValue? Value { get; set; }
}

public class BoolInput : Input {
    public override InputType Type => InputType.Boolean;
    public bool? Value { get; set; }
}

public class StringInput : Input {
    public override InputType Type => InputType.String;
    public string? Value { get; set; }
}

public class IntInput : Input {
    public override InputType Type => InputType.Int;
    public long? Value { get; set; }
}

public class FloatInput : Input {
    public override InputType Type => InputType.Int;
    public double? Value { get; set; }
}