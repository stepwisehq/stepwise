namespace StepWise.Signaling;

public abstract record Signal
{
    public Guid Id { get; init; }
    public Guid ClientId { get; init; }
    public string Revision { get; init; } = "";
}
