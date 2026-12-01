using Microsoft.EntityFrameworkCore;
using StepWise.Data.Models;

namespace StepWise.Secrets;


public class Secret {
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Organization? Org { get; init; }
    public required int OrgId { get; init; }
    public int? WorkspaceId { get; init; }
    public required string Name { get; init; }
    public required string Value { get; init; }
}