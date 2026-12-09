using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using StepWise.Data.Models;

namespace StepWise.Signaling;

public partial class PgNotifyService(
    IServiceScopeFactory scopeFactory,
    SignalSerializer serializer,
    SignalBus signalBus,
    ILogger<PgNotifyService> logger
) : BackgroundService
{
    const string ChannelName = "stepwise_signals";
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
        _outbound.Writer.TryComplete();
        return base.StopAsync(cancellationToken);
    }

    public override void Dispose()
    {
        _subscription?.Dispose();
        _outbound.Writer.TryComplete();
        base.Dispose();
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
        var retryCount = 0;
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
                var conn = (NpgsqlConnection)db.Database.GetDbConnection();
                await db.Database.OpenConnectionAsync(ct);
                retryCount = 0;

                await foreach (var signal in _outbound.Reader.ReadAllAsync(ct))
                {
                    var payload = serializer.Serialize(signal);
                    await using var cmd = conn.CreateCommand();
                    cmd.CommandText = "SELECT pg_notify(@channel, @payload)";
                    cmd.Parameters.AddWithValue("channel", ChannelName);
                    cmd.Parameters.AddWithValue("payload", payload);
                    await cmd.ExecuteNonQueryAsync(ct);
                }
                break;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                PgNotifyOutboundPumpFailed(ex);
                await BackoffDelay(retryCount++, ct);
            }
        }
    }

    async Task ListenWithReconnectAsync(CancellationToken stoppingToken)
    {
        var retryCount = 0;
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
                await BackoffDelay(retryCount++, stoppingToken);
            }
        }
    }

    async Task ListenLoopAsync(CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        await db.Database.OpenConnectionAsync(ct);

        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = $"LISTEN {ChannelName}";
            await cmd.ExecuteNonQueryAsync(ct);
        }

        PgNotifyListeningStarted(ChannelName, signalBus.ClientId);

        conn.Notification += OnNotification;
        try
        {
            while (!ct.IsCancellationRequested)
                await conn.WaitAsync(ct);
        }
        finally
        {
            conn.Notification -= OnNotification;
        }
    }

    void OnNotification(object sender, NpgsqlNotificationEventArgs e)
    {
        try
        {
            var signal = serializer.Deserialize(e.Payload);
            if (signal is null || signal.ClientId == signalBus.ClientId || signal.Id == Guid.Empty || signal.ClientId == Guid.Empty)
                return;

            PgNotifyRemoteSignalReceived(signal.GetType().Name, signal.Id, signal.ClientId);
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
    partial void PgNotifyRemoteSignalReceived(string signalType, Guid signalId, Guid remoteClientId);

    [LoggerMessage(LogLevel.Error, "Error processing PgNotify payload")]
    partial void PgNotifyNotificationProcessingFailed(Exception error, string payload);


    static Task BackoffDelay(int retryCount, CancellationToken ct) =>
        Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, Math.Min(5, retryCount))), ct);
}
