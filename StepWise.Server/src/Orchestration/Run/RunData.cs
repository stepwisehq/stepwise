using System.Text.Json;
using System.Text.Json.Nodes;

namespace StepWise.Orchestration;

public class RunData {
    public int OrgId { get; init; }
    public Guid Id { get; init; }
    public Run? Run { get; init; }
    public Guid RunId { get; init; }
    public Guid? InputStepId { get; init; }
    public Guid? OutputStepId { get; init; }

    public JsonNode? Data { get; init; }
}