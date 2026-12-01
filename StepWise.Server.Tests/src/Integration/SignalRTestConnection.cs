using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Primitives;

namespace StepWise.Server.Tests;

public class SignalRTestConnection(WebSocket socket) : IAsyncDisposable
{
    private const char RecordSeparator = '\u001e';
    private readonly List<JsonElement> _messages = [];
    private int _nextInvocationId;
    private bool _closed;

    public static async Task<SignalRTestConnection> ConnectAsync(
        CustomWebApplicationFactory<Program> factory,
        AuthorizationTestUser user,
        string path)
    {
        var client = factory.Server.CreateWebSocketClient();
        client.ConfigureRequest = context =>
        {
            context.Headers[AuthorizationTestAuthenticationHandler.UserIdHeader] = user.Id.ToString();
            context.Headers[AuthorizationTestAuthenticationHandler.EmailHeader] = user.Email;
            context.Headers[AuthorizationTestAuthenticationHandler.OrganizationIdHeader] =
                new StringValues(user.OrganizationIds.Select(id => id.ToString()).ToArray());
        };

        var socket = await client.ConnectAsync(new Uri($"ws://localhost{path}"), CancellationToken.None);
        var connection = new SignalRTestConnection(socket);
        await connection.SendRawAsync("{\"protocol\":\"json\",\"version\":1}");
        var handshake = await connection.ReceiveMatchingAsync(
            message => !message.TryGetProperty("type", out _),
            TimeSpan.FromSeconds(5));
        if (handshake is null) throw new InvalidOperationException("SignalR handshake failed.");
        if (handshake.Value.TryGetProperty("error", out var error))
            throw new InvalidOperationException(error.GetString() ?? "SignalR handshake failed.");
        return connection;
    }

    public async Task<JsonElement> InvokeAsync(string target, params object?[] arguments)
    {
        var invocationId = Interlocked.Increment(ref _nextInvocationId).ToString();
        await SendAsync(new {type = 1, invocationId, target, arguments});
        return await ReceiveMatchingAsync(
                message =>
                    message.TryGetProperty("type", out var type) && type.GetInt32() == 3 &&
                    message.GetProperty("invocationId").GetString() == invocationId,
                TimeSpan.FromSeconds(5))
            ?? throw new InvalidOperationException($"SignalR invocation '{target}' did not complete.");
    }

    public Task<JsonElement?> ReceiveInvocationAsync(string target, TimeSpan timeout) =>
        ReceiveMatchingAsync(
            message =>
                message.TryGetProperty("type", out var type) && type.GetInt32() == 1 &&
                message.GetProperty("target").GetString() == target,
            timeout);

    public async Task<bool> WaitForCloseAsync(TimeSpan timeout)
    {
        using var cancellation = new CancellationTokenSource(timeout);
        try
        {
            while (!_closed)
            {
                await ReceiveSocketMessageAsync(cancellation.Token);
            }
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
        }
        return _closed;
    }

    public async ValueTask DisposeAsync()
    {
        if (socket.State is WebSocketState.Open or WebSocketState.CloseReceived)
        {
            await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, null, CancellationToken.None);
        }
        socket.Dispose();
    }

    private async Task SendAsync(object message) =>
        await SendRawAsync(JsonSerializer.Serialize(message));

    private async Task SendRawAsync(string message)
    {
        var payload = Encoding.UTF8.GetBytes($"{message}{RecordSeparator}");
        await socket.SendAsync(payload, WebSocketMessageType.Text, true, CancellationToken.None);
    }

    private async Task<JsonElement?> ReceiveMatchingAsync(
        Func<JsonElement, bool> predicate,
        TimeSpan timeout)
    {
        using var cancellation = new CancellationTokenSource(timeout);
        try
        {
            while (true)
            {
                var index = _messages.FindIndex(message => predicate(message));
                if (index >= 0)
                {
                    var message = _messages[index];
                    _messages.RemoveAt(index);
                    return message;
                }
                if (_closed) return null;
                await ReceiveSocketMessageAsync(cancellation.Token);
            }
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            return null;
        }
    }

    private async Task ReceiveSocketMessageAsync(CancellationToken cancellationToken)
    {
        var buffer = new byte[4096];
        using var payload = new MemoryStream();
        WebSocketReceiveResult result;
        do
        {
            result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken);
            if (result.MessageType == WebSocketMessageType.Close)
            {
                _closed = true;
                return;
            }
            payload.Write(buffer, 0, result.Count);
        } while (!result.EndOfMessage);

        var messages = Encoding.UTF8.GetString(payload.ToArray())
            .Split(RecordSeparator, StringSplitOptions.RemoveEmptyEntries);
        _messages.AddRange(messages.Select(message => JsonDocument.Parse(message).RootElement.Clone()));
    }
}
