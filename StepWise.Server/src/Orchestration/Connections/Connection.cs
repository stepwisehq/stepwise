using StepWise.Data.Models;

namespace StepWise.Orchestration;

public abstract class Connection {
    public Guid Id { get; init; } = Guid.NewGuid();
    public Organization? Org { get; init; }
    public required int OrgId { get; init; }
    public int? WorkspaceId { get; init; }
    public required string Name { get; init; }
}

public enum HttpAuthMethod {
    None = 0,
    BasicAuth = 1,
    Token = 2,
}

public enum HttpSigningMethod {
    None = 0,
}

public abstract class HttpConnection : Connection {
    public HttpAuthMethod AuthMethod { get; init; }
    public HttpSigningMethod SigningMethod { get; init; }
    public string? Username { get; init; }
    public string? Password { get; init; }
}