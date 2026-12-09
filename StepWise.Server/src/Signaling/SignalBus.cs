using System.Reflection;

namespace StepWise.Signaling;

public partial class SignalBus(ILogger<SignalBus> logger)
{
    public Guid ClientId { get; } = Guid.CreateVersion7();
    public string Revision { get; } = typeof(SignalBus).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "local";

    readonly Lock _lock = new();
    readonly Dictionary<Type, List<Func<Signal, Task>>> _handlers = [];
    readonly List<Func<Signal, Task>> _allHandlers = [];

    public IDisposable Subscribe<T>(Func<T, Task> handler) where T : Signal
    {
        Func<Signal, Task> wrapper = signal => handler((T)signal);
        lock (_lock)
        {
            if (!_handlers.TryGetValue(typeof(T), out var list))
            {
                list = [];
                _handlers[typeof(T)] = list;
            }
            list.Add(wrapper);
        }

        return new Subscription(() =>
        {
            lock (_lock)
            {
                if (_handlers.TryGetValue(typeof(T), out var list))
                    list.Remove(wrapper);
            }
        });
    }

    public IDisposable SubscribeAll(Func<Signal, Task> handler)
    {
        lock (_lock) _allHandlers.Add(handler);
        return new Subscription(() => { lock (_lock) _allHandlers.Remove(handler); });
    }

    public void Publish(Signal signal)
    {
        if (signal.Id == default)
            signal = signal with { Id = Guid.CreateVersion7(), ClientId = ClientId, Revision = Revision };

        Func<Signal, Task>[] handlers;
        lock (_lock)
        {
            var typed = _handlers.TryGetValue(signal.GetType(), out var list) ? list : [];
            handlers = [.. typed, .. _allHandlers];
        }

        foreach (var handler in handlers)
        {
            try
            {
                var task = handler(signal);
                if (!task.IsCompletedSuccessfully)
                    _ = LogFaults(task);
            }
            catch (Exception ex)
            {
                SignalHandlerFailed(ex);
            }
        }
    }

    async Task LogFaults(Task task)
    {
        try { await task; }
        catch (Exception ex) { SignalHandlerFailed(ex); }
    }

    [LoggerMessage(LogLevel.Error, "Signal handler failed")]
    partial void SignalHandlerFailed(Exception error);

    sealed class Subscription(Action onDispose) : IDisposable
    {
        public void Dispose() => onDispose();
    }

}
