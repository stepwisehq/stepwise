using System.Text.Json;
using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using OrderAI.OrderWeb.Data;
namespace OrderAI.OrderWeb.Signaling;

public partial class PgNotifyService(
    IDbContextFactory<OrderAIDbContext> dbContextFactory,
    SignalBus signalBus,
    ILogger<PgNotifyService> logger
) : BackgroundService
{
    const string ChannelName = "signals";
    readonly Channel<Signal> _outbound = System.Threading.Channels.Channel.CreateUnbounded<Signal>();
    IDisposable? _subscription;

    public override Task StartAsync(CancellationToken cancellationToken)
    {
        _subscription = signalBus.SubscribeAll(signal =>
        {
            if (signal.ClientId == signalBus.ClientId)
                _outbound.Writer.TryWrite(signal);
            return Task.CompletedTask;
        });
        return base.StartAsync(cancellationToken);
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        _subscription?.Dispose();
        _outbound.Writer.Complete();
        return base.StopAsync(cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.WhenAll(
            ListenWithReconnectAsync(stoppingToken),
            PumpOutboundAsync(stoppingToken)
        );
    }

    async Task PumpOutboundAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await using var db = await dbContextFactory.CreateDbContextAsync(ct);
                var conn = (NpgsqlConnection)db.Database.GetDbConnection();
                await conn.OpenAsync(ct);

                await foreach (var signal in _outbound.Reader.ReadAllAsync(ct))
                {
                    var payload = JsonSerializer.Serialize(signal);
                    await using var cmd = conn.CreateCommand();
                    cmd.CommandText = "SELECT pg_notify(@channel, @payload)";
                    cmd.Parameters.AddWithValue("channel", ChannelName);
                    cmd.Parameters.AddWithValue("payload", payload);
                    await cmd.ExecuteNonQueryAsync(ct);
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                PgNotifyOutboundPumpFailed(ex);
                await BackoffDelay(ct);
            }
        }
    }

    async Task ListenWithReconnectAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ListenLoopAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                PgNotifyListenerFailed(ex);
                await BackoffDelay(stoppingToken);
            }
        }
    }

    async Task ListenLoopAsync(CancellationToken ct)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(ct);
        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        await conn.OpenAsync(ct);

        conn.Notification += OnNotification;

        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = $"LISTEN {ChannelName}";
            await cmd.ExecuteNonQueryAsync(ct);
        }

        PgNotifyListeningStarted(ChannelName, signalBus.ClientId);
        ResetBackoff();

        while (!ct.IsCancellationRequested)
            await conn.WaitAsync(ct);
    }

    void OnNotification(object sender, NpgsqlNotificationEventArgs e)
    {
        try
        {
            var signal = JsonSerializer.Deserialize<Signal>(e.Payload);
            if (signal is null || signal.ClientId == signalBus.ClientId)
                return;

            PgNotifyRemoteSignalReceived(signal.GetType().Name, signal.Id, signal.ClientId, e.Payload);
            signalBus.Publish(signal);
        }
        catch (Exception ex)
        {
            PgNotifyNotificationProcessingFailed(ex, e.Payload);
        }
    }

    [LoggerMessage(LogLevel.Information, "PgNotify listening on channel '{Channel}' (clientId: {ClientId})")]
    partial void PgNotifyListeningStarted(string channel, Guid clientId);

    [LoggerMessage(LogLevel.Error, "PgNotify listener failed, reconnecting...")]
    partial void PgNotifyListenerFailed(Exception error);

    [LoggerMessage(LogLevel.Error, "PgNotify outbound pump failed, reconnecting...")]
    partial void PgNotifyOutboundPumpFailed(Exception error);

    [LoggerMessage(LogLevel.Information, "PgNotify received remote signal {SignalType} (id: {SignalId}, from: {RemoteClientId})")]
    partial void PgNotifyRemoteSignalReceived(string signalType, Guid signalId, Guid remoteClientId, string payload);

    [LoggerMessage(LogLevel.Error, "Error processing PgNotify payload")]
    partial void PgNotifyNotificationProcessingFailed(Exception error, string payload);


    int _retryCount;

    async Task BackoffDelay(CancellationToken ct)
    {
        var delay = TimeSpan.FromSeconds(Math.Min(30, Math.Pow(2, _retryCount)));
        _retryCount++;
        await Task.Delay(delay, ct);
    }

    void ResetBackoff() => _retryCount = 0;
}
