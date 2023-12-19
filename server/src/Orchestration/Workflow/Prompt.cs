using System.Text.Json.Nodes;
using StepWise.Data.Models;

namespace StepWise.Orchestration;


public interface IResponseRecord {}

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
    StepId { get; init; }
    public Step?
    Step { get; set; }
    public virtual bool
    IsSatisfied { get; protected set; }


    public abstract IEnumerable<ResponseRecord> GetResponses();

    public virtual JsonObject GetResult() {
        var result = new JsonObject {
            ["type"] = Type.ToString(),
            ["responses"] = new JsonArray(),
        };

        return result;
    }
}

public abstract class Prompt<TValue>: Prompt {
    public abstract TValue? Value { get; set; }
}

public class ApprovalPrompt : Prompt {
    public override PromptType
    Type => PromptType.Approval;

    public List<Guid> Users { get; set; } = new();
    public List<Guid> Groups { get; set; } = new();

    public List<ApprovalResponseRecord>
    Responses { get; init; } = new();


    public override List<ApprovalResponseRecord> GetResponses() => Responses;

    public void Respond(ApprovalResponse resp) {
        if (Step?.Status != StepStatus.Running)
            throw new Exception("Step must be running to response!");
        if (!Users.Contains(resp.AuthorId))
            throw new Exception("User is not in list of approvers!");

        var existingResp = Responses.Find(r => r.AuthorId == resp.AuthorId);
        if (existingResp is not null) existingResp.Decision = resp.Decision;
        else Responses.Add(new ApprovalResponseRecord {AuthorId = resp.AuthorId, Decision = resp.Decision, Prompt = this});

        var usersSatisfied = false;

        if (Users.All(u => Responses.Any(r => r.Decision && r.AuthorId == u)))
            usersSatisfied = true;

        IsSatisfied = usersSatisfied;
    }

    public override JsonObject GetResult() {
        var result = base.GetResult();
        var responses = result["responses"]!.AsArray();

        foreach (var resp in Responses) {
            responses.Add(new JsonObject {
                ["authorId"] = resp.AuthorId,
                ["value"] = resp.Decision
            });
        }

        return result;
    }
}

public class AckPrompt : Prompt {
    public override PromptType
    Type => PromptType.Ack;
    public List<AckResponseRecord>
    Responses { get; init; } = new();

    public override List<AckResponseRecord> GetResponses() => Responses;

    public void Respond(AckResponse resp) {
        if (Responses.Count > 0)
            throw new Exception("Multiple responses not supported!");
        else {
            var respRecord = new AckResponseRecord {
                Prompt = this,
                AuthorId = resp.AuthorId,
            };
            Responses.Add(respRecord);
            IsSatisfied = true;
        }
    }

    public override JsonObject GetResult() {
        var result = base.GetResult();
        var responses = result["responses"]!.AsArray();

        foreach (var resp in Responses) {
            responses.Add(new JsonObject {
                ["authorId"] = resp.AuthorId,
            });
        }

        return result;
    }
}


public record Response(Guid AuthorId, string StepKey, string PromptKey) {}

public record AckResponse(Guid AuthorId, string stepKey, string promptKey) : Response(AuthorId, stepKey, promptKey) {}

public record ApprovalResponse(Guid AuthorId, string stepKey, string promptKey, bool Decision) : Response(AuthorId, stepKey, promptKey);

public abstract class ResponseRecord {
    public Guid
    Id { get; init; }
    public abstract PromptType
    Type { get; }
    public Prompt?
    Prompt { get; set; }
    public Guid
    PromptId { get; init; }
    public ApplicationUser?
    Author { get; init; }
    public Guid
    AuthorId { get; init; }

    public DateTime
    CreatedAt { get; } = DateTime.UtcNow;
    public DateTime?
    UpdatedAt { get; set; }


    public abstract JsonNode GetOutput();

    public Guid? StepId { get => Prompt?.Step?.Id; set {} }
    public Guid? ExecutionId { get => Prompt?.Step?.Execution?.Id; set {} }
}

public class AckResponseRecord : ResponseRecord {
    public override PromptType
    Type { get; } = PromptType.Ack;

    public override JsonNode GetOutput() =>
        new JsonObject() {
            ["authorId"] = AuthorId,
        };
}

public class ApprovalResponseRecord : ResponseRecord {
    public override PromptType
    Type { get; } = PromptType.Approval;
    public bool
    Decision { get; set; }

    public override JsonNode GetOutput() =>
        new JsonObject() {
            ["authorId"] = AuthorId,
            ["value"] = Decision
        };
}

public static class PromptExtensions {
    public static ApprovalPrompt Create(this ApprovalPromptSpec spec, string key, BuildContext ctx) {
        var users = spec.Users.Select(u => ctx.UserMap[u]).ToList();
        var groups = spec.Groups.Select(g => ctx.GroupMap[g]).ToList();

        return new() {
            Key = key,
            Users = users,
            Groups = groups,
        };
    }
}