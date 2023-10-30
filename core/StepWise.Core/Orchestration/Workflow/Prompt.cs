using CommandLine;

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
    public Step?
    ExecutionStep { get; init; }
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

public class ApprovalPrompt : Prompt {
    public override PromptType
    Type => PromptType.Boolean;

    public List<Guid> Users { get; set; } = new();
    public List<Guid> Groups { get; set; } = new();

    public List<ApprovalResponseRecord>
    Responses { get; init; } = new();

    public void Respond(Guid authorId, bool decision) {
        if (!Users.Contains(authorId))
            throw new Exception("User is not in list of approvers!");

        var resp = Responses.Find(r => r.AuthorId == authorId);
        if (resp is not null) resp.Decision = decision;
        else Responses.Add(new ApprovalResponseRecord {AuthorId = authorId, Decision = decision});
    }
}

public class AckPrompt : Prompt {
    public override PromptType
    Type => PromptType.Ack;
    public List<AckResponseRecord>
    Responses { get; init; } = new();

    public void Respond(Guid authorId) {
        if (Responses.Count > 0)
            throw new Exception("Multiple responses not supported!");
        else {
            var resp = new AckResponseRecord {
                AuthorId = authorId,
            };
            this.Responses.Add(resp);
            IsSatisfied = true;
        }
    }
}


public record Response {}

public record AckResponse : Response {}

public record ApprovalResponse(bool Decision) : Response;


public enum ResponseType {
    Ack,
    Approval
}

public abstract class ResponseRecord {
    public abstract ResponseType
    Type { get; }
    public Prompt?
    Prompt { get; set; }
    public Guid
    PromptId { get; init; }
    public Guid
    AuthorId { get; init; }
}

public class AckResponseRecord : ResponseRecord {
    public override ResponseType
    Type { get; } = ResponseType.Ack;
}

public class ApprovalResponseRecord : ResponseRecord {
    public override ResponseType
    Type { get; } = ResponseType.Approval;
    public bool
    Decision { get; set; }
}

public static class PromptExtensions {
    public static ApprovalPrompt Create(this ApprovalPromptSpec spec, string key, Dictionary<string, Guid> userMap) {
        var users = spec.Users.Select(u => userMap[u]).ToList();
        var groups = spec.Groups.Select(g => userMap[g]).ToList();

        return new() {
            Key = key,
            Users = users,
            Groups = groups,
        };
    }
}