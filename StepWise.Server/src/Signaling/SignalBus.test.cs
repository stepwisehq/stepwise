using Microsoft.Extensions.Logging.Abstractions;
using OrderAI.OrderWeb.Signaling;
using Xunit;

namespace OrderAI.OrderWeb.Tests;

public class SignalBusTests
{
    record TestSignal(string Value) : Signal;
    record OtherSignal(int Number) : Signal;

    static SignalBus CreateBus() => new(NullLogger<SignalBus>.Instance);

    [Fact]
    public async Task Subscribe_Publish_HandlerReceivesSignal()
    {
        var bus = CreateBus();
        var tcs = new TaskCompletionSource<TestSignal>();

        bus.Subscribe<TestSignal>(signal =>
        {
            tcs.SetResult(signal);
            return Task.CompletedTask;
        });

        bus.Publish(new TestSignal("hello"));

        var received = await tcs.Task.WaitAsync(TimeSpan.FromSeconds(1));
        Assert.Equal("hello", received.Value);
    }

    [Fact]
    public void Publish_NoSubscribers_DoesNotThrow()
    {
        var bus = CreateBus();
        bus.Publish(new TestSignal("nobody listening"));
    }

    [Fact]
    public async Task Dispose_RemovesSubscription()
    {
        var bus = CreateBus();
        var callCount = 0;
        var tcs = new TaskCompletionSource();

        var sub = bus.Subscribe<TestSignal>(_ =>
        {
            callCount++;
            tcs.TrySetResult();
            return Task.CompletedTask;
        });

        bus.Publish(new TestSignal("first"));
        await tcs.Task.WaitAsync(TimeSpan.FromSeconds(1));
        Assert.Equal(1, callCount);

        sub.Dispose();

        bus.Publish(new TestSignal("second"));
        await Task.Delay(50);
        Assert.Equal(1, callCount);
    }

    [Fact]
    public async Task MultipleSubscribers_AllReceive()
    {
        var bus = CreateBus();
        var results = new List<string>();
        var tcs = new TaskCompletionSource();

        bus.Subscribe<TestSignal>(s => { lock (results) results.Add($"a:{s.Value}"); return Task.CompletedTask; });
        bus.Subscribe<TestSignal>(s => { lock (results) results.Add($"b:{s.Value}"); tcs.SetResult(); return Task.CompletedTask; });

        bus.Publish(new TestSignal("x"));
        await tcs.Task.WaitAsync(TimeSpan.FromSeconds(1));

        Assert.Contains("a:x", results);
        Assert.Contains("b:x", results);
    }

    [Fact]
    public async Task DifferentTypes_AreIsolated()
    {
        var bus = CreateBus();
        var tcsTest = new TaskCompletionSource<TestSignal>();
        var tcsOther = new TaskCompletionSource<OtherSignal>();

        bus.Subscribe<TestSignal>(s => { tcsTest.SetResult(s); return Task.CompletedTask; });
        bus.Subscribe<OtherSignal>(s => { tcsOther.SetResult(s); return Task.CompletedTask; });

        bus.Publish(new TestSignal("hello"));
        var receivedTest = await tcsTest.Task.WaitAsync(TimeSpan.FromSeconds(1));
        Assert.Equal("hello", receivedTest.Value);
        Assert.False(tcsOther.Task.IsCompleted);

        bus.Publish(new OtherSignal(42));
        var receivedOther = await tcsOther.Task.WaitAsync(TimeSpan.FromSeconds(1));
        Assert.Equal(42, receivedOther.Number);
    }

    [Fact]
    public async Task ConcurrentSubscribeAndPublish_IsSafe()
    {
        var bus = CreateBus();
        var count = 0;

        var tasks = Enumerable.Range(0, 100).Select(i => Task.Run(() =>
        {
            var sub = bus.Subscribe<TestSignal>(_ =>
            {
                Interlocked.Increment(ref count);
                return Task.CompletedTask;
            });

            bus.Publish(new TestSignal($"msg-{i}"));

            if (i % 2 == 0) sub.Dispose();
        }));

        await Task.WhenAll(tasks);
        await Task.Delay(100);

        Assert.True(count > 0);
    }

    [Fact]
    public async Task Publish_StampsIdAndClientId()
    {
        var bus = CreateBus();
        var tcs = new TaskCompletionSource<TestSignal>();

        bus.Subscribe<TestSignal>(signal =>
        {
            tcs.SetResult(signal);
            return Task.CompletedTask;
        });

        bus.Publish(new TestSignal("stamped"));

        var received = await tcs.Task.WaitAsync(TimeSpan.FromSeconds(1));
        Assert.Equal("stamped", received.Value);
        Assert.Equal(bus.ClientId, received.ClientId);
        Assert.NotEqual(Guid.Empty, received.Id);
    }

    [Fact]
    public async Task Publish_PreExistingSignal_PreservesIdAndClientId()
    {
        var bus = CreateBus();
        var foreignClientId = Guid.NewGuid();
        var signalId = Guid.CreateVersion7();
        var tcs = new TaskCompletionSource<TestSignal>();

        bus.Subscribe<TestSignal>(signal =>
        {
            tcs.SetResult(signal);
            return Task.CompletedTask;
        });

        bus.Publish(new TestSignal("foreign") { Id = signalId, ClientId = foreignClientId });

        var received = await tcs.Task.WaitAsync(TimeSpan.FromSeconds(1));
        Assert.Equal("foreign", received.Value);
        Assert.Equal(foreignClientId, received.ClientId);
        Assert.Equal(signalId, received.Id);
    }

    [Fact]
    public async Task SubscribeAll_ReceivesAllSignalTypes()
    {
        var bus = CreateBus();
        var signals = new List<Signal>();
        var tcs = new TaskCompletionSource();

        bus.SubscribeAll(signal =>
        {
            lock (signals) signals.Add(signal);
            if (signals.Count == 2) tcs.TrySetResult();
            return Task.CompletedTask;
        });

        bus.Publish(new TestSignal("a"));
        bus.Publish(new OtherSignal(1));

        await tcs.Task.WaitAsync(TimeSpan.FromSeconds(1));
        Assert.Equal(2, signals.Count);
    }

    [Fact]
    public void Publish_HandlerThrows_DoesNotThrow()
    {
        var bus = CreateBus();
        var called = false;

        bus.Subscribe<TestSignal>(_ => throw new InvalidOperationException("boom"));
        bus.Subscribe<TestSignal>(_ => { called = true; return Task.CompletedTask; });

        bus.Publish(new TestSignal("x"));

        Assert.True(called);
    }
}
