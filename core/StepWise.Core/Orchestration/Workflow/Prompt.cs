namespace StepWise.Orchestration;


public abstract class Prompt {
    public Guid
    Id { get; init; }
    public abstract PromptType
    Type { get; }
    public required string
    Key { get; init; }
    public string?
    Name { get; init; }
    public Guid
    ExecutionStepId { get; init; }
    public required Step
    ExecutionStep { get; init; }
    public List<Response>
    Responses { get; init; } = new();
    public virtual bool
    IsSatisfied { get; protected set; }
}

public abstract class Prompt<TValue>: Prompt {
    public abstract TValue? Value { get; set; }
}

// public class PromptBool : Prompt<bool?> {
//     public override PromptType
//     Type => PromptType.Boolean;
//     public override bool? Value { get; set; }

//     public override void SetValue(object? value) {
//         if (value is not bool b) throw new ArgumentException("Value must be bool");
//         Value = b;
//         IsSatisfied = true;
//     }

//     public override object? GetValue() => Value;
// }

// public class PromptText : Prompt<string?> {
//     public override PromptType
//     Type => PromptType.Text;
//     public override string? Value { get; set; }

//     public override void SetValue(object? value) {
//         if (value is not string s) throw new ArgumentException("Value must be bool");
//         Value = s;
//         IsSatisfied = true;
//     }

//     public override object? GetValue() => Value;
// }

// public class PromptNumber : Prompt<double?> {
//     public override PromptType
//     Type => PromptType.Number;
//     public override double? Value { get; set; }

//     public override void SetValue(object? value) {
//         if (value is not double s) throw new ArgumentException("Value must be double");
//         Value = s;
//         IsSatisfied = true;
//     }

//     public override object? GetValue() => Value;
// }

// public class PromptApproval : Prompt<bool?> {
//     public override PromptType
//     Type => PromptType.Boolean;
//     public override bool? Value { get; set; }

//     public override void SetValue(object? value) {
//         if (value is not bool b) throw new ArgumentException("Value must be bool");
//         Value = b;
//         IsSatisfied = true;
//     }

//     public override object? GetValue() => Value;
// }

public class PromptAck : Prompt {
    public override PromptType
    Type => PromptType.Ack;

    public void Respond(AckResponse resp) {
        if (Responses.Count > 0)
            throw new Exception("Multiple responses!");
        else {
            Responses.Add(resp);
            IsSatisfied = true;
        }
    }
}


public abstract class Response {
    public Prompt?
    Prompt { get; init; }
    public Guid
    PromptId { get; init; }
    public Guid
    AuthorId { get; init; }
}

public class AckResponse : Response {}

public class ApprovalResponse : Response {

}