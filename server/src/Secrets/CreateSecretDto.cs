namespace StepWise.Secrets;


public record CreateSecretDto {
    public required string Name { get; init; }
    public required string Value { get; init; }
}