using System.Text.Json.Serialization;


namespace OrderAI.OrderWeb.Signaling;


public abstract record Signal
{
    public Guid Id { get; init; }
    public Guid ClientId { get; init; }
    public string Revision { get; init; } = "";
}

public record OrderUpdated(Guid OrderId) : Signal;
public record CallUpdated(Guid CallId) : Signal;
public record CallReceived(Guid CallId) : Signal;
public record DrainHeartbeat(int ActiveConnections) : Signal;