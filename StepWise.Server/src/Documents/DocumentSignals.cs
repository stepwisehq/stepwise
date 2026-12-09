using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using StepWise.Data.Models;
using StepWise.Hubs;
using StepWise.Signaling;

namespace StepWise.Documents;

public record DocumentCommitted(Guid DocId, int Version) : Signal;

public class DocumentSignalRelay(
    SignalBus signals,
    IServiceScopeFactory scopeFactory,
    IHubContext<DocHub, IDocClient> hub) : IHostedService, IDisposable
{
    private IDisposable? _subscription;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _subscription = signals.Subscribe<DocumentCommitted>(Relay);
        return Task.CompletedTask;
    }

    private async Task Relay(DocumentCommitted signal)
    {
        // The originating hub already awaits delivery to its local clients.
        if (signal.ClientId == signals.ClientId) return;

        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var commit = await db.DocCommits.AsNoTracking()
            .SingleOrDefaultAsync(c => c.DocId == signal.DocId && c.Version == signal.Version);
        if (commit is null) return;

        await hub.Clients.Group($"write:{signal.DocId}").Commit([commit]);
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        Dispose();
        return Task.CompletedTask;
    }

    public void Dispose() => _subscription?.Dispose();
}
