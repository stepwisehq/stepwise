using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using StepWise.Orchestration.Tasks;
using Xunit;

namespace StepWise.Execution;

public class TaskExecutorTests {
    [Fact]
    public async Task ExecuteAsync_PreparedAttempt_PassesIdentityInputAndCancellation() {
        using var services = new ServiceCollection().BuildServiceProvider();
        var registry = new TaskRegistry();
        registry.Register<EchoTask>("echo");
        var attempt = new PreparedAttempt(Guid.NewGuid(), Guid.NewGuid(), "echo", JsonValue.Create("input"));
        using var cancellation = new CancellationTokenSource();

        var execution = new ExecutionServices(attempt);
        await new TaskExecutor(registry, services, execution).ExecuteAsync(cancellation.Token);
        var result = Assert.Single(execution.Results);

        Assert.True(result.Success);
        var expected = new JsonObject {
            ["taskId"] = attempt.TaskId,
            ["attemptId"] = attempt.AttemptId,
            ["input"] = "input",
            ["canBeCanceled"] = true
        };
        Assert.True(JsonNode.DeepEquals(expected, result.Data));
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("activation")]
    [InlineData("execution")]
    public async Task ExecuteAsync_PluginFailure_SubmitsTaskFailure(string task) {
        using var services = new ServiceCollection().BuildServiceProvider();
        var registry = new TaskRegistry();
        registry.Register<ActivationFailureTask>("activation");
        registry.Register<ExecutionFailureTask>("execution");

        var execution = new ExecutionServices(new(Guid.NewGuid(), Guid.NewGuid(), task, null));
        await new TaskExecutor(registry, services, execution).ExecuteAsync();
        var result = Assert.Single(execution.Results);

        Assert.False(result.Success);
        Assert.Equal("StepWise.TaskError", result.Error);
        Assert.False(string.IsNullOrWhiteSpace(result.Cause));
    }

    [Fact]
    public async Task ExecuteAsync_FetchFailure_SubmitsPreparationFailureWithoutActivatingPlugin() {
        var lifetime = new PluginLifetime();
        using var services = new ServiceCollection().AddSingleton(lifetime).BuildServiceProvider();
        var registry = new TaskRegistry();
        registry.Register<LifetimeTask>("lifetime");
        var execution = new ExecutionServices(new(Guid.NewGuid(), Guid.NewGuid(), "lifetime", null)) {
            Fetch = _ => throw new InvalidOperationException("Cannot fetch")
        };

        await new TaskExecutor(registry, services, execution).ExecuteAsync();

        Assert.Equal("StepWise.PreparationFailed", Assert.Single(execution.Results).Error);
        Assert.False(lifetime.Activated);
    }

    [Theory]
    [InlineData("before-fetch")]
    [InlineData("after-fetch")]
    [InlineData("execution")]
    public async Task ExecuteAsync_Canceled_PropagatesWithoutReporting(string phase) {
        using var cancellation = new CancellationTokenSource();
        var lifetime = new PluginLifetime();
        using var services = new ServiceCollection().AddSingleton(cancellation).AddSingleton(lifetime).BuildServiceProvider();
        var registry = new TaskRegistry();
        registry.Register<CancellationTask>("cancel");
        registry.Register<LifetimeTask>("lifetime");
        var attempt = new PreparedAttempt(Guid.NewGuid(), Guid.NewGuid(), phase == "execution" ? "cancel" : "lifetime", null);
        var fetched = false;
        var execution = new ExecutionServices(attempt) {
            Fetch = token => {
                Assert.Equal(cancellation.Token, token);
                fetched = true;
                if (phase == "after-fetch") cancellation.Cancel();
                return Task.FromResult(attempt);
            }
        };
        if (phase == "before-fetch") cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new TaskExecutor(registry, services, execution).ExecuteAsync(cancellation.Token));

        Assert.Equal(phase != "before-fetch", fetched);
        Assert.False(lifetime.Activated);
        Assert.Empty(execution.Results);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ExecuteAsync_ResultDelivery_CompletesBeforePluginCleanupEvenWhenCanceled(bool submissionFails) {
        using var cancellation = new CancellationTokenSource();
        var lifetime = new PluginLifetime();
        using var services = new ServiceCollection().AddSingleton(lifetime).AddSingleton(cancellation).BuildServiceProvider();
        var registry = new TaskRegistry();
        registry.Register<LifetimeTask>("lifetime");
        var execution = new ExecutionServices(new(Guid.NewGuid(), Guid.NewGuid(), "lifetime", null)) {
            Submit = async result => {
                Assert.True(cancellation.IsCancellationRequested);
                Assert.False(lifetime.Disposed);
                await Task.Yield();
                Assert.False(lifetime.Disposed);
                if (submissionFails) throw new InvalidOperationException("Cannot submit");
            }
        };
        var run = new TaskExecutor(registry, services, execution).ExecuteAsync(cancellation.Token);

        if (submissionFails) {
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => run);
            Assert.Equal("Cannot submit", exception.Message);
        } else {
            await run;
        }

        Assert.True(Assert.Single(execution.Results).Success);
        Assert.True(lifetime.Disposed);
    }

    private class ExecutionServices(PreparedAttempt attempt) : ITaskExecutionServices {
        public List<TaskResult> Results { get; } = [];
        public Func<CancellationToken, Task<PreparedAttempt>>? Fetch { get; init; }
        public Func<TaskResult, Task>? Submit { get; init; }

        public Task<PreparedAttempt> GetAssignmentAsync(CancellationToken cancellationToken) =>
            Fetch?.Invoke(cancellationToken) ?? Task.FromResult(attempt);

        public Task SubmitResultAsync(TaskResult result) {
            Results.Add(result);
            return Submit?.Invoke(result) ?? Task.CompletedTask;
        }
    }

    public class PluginLifetime {
        public bool Activated { get; set; }
        public bool Disposed { get; set; }
    }

    public class LifetimeTask : ITask, IAsyncDisposable {
        private readonly PluginLifetime lifetime;
        private readonly CancellationTokenSource? cancellation;

        public LifetimeTask(PluginLifetime lifetime, CancellationTokenSource? cancellation = null) {
            this.lifetime = lifetime;
            this.cancellation = cancellation;
            lifetime.Activated = true;
        }

        public Task<ITaskResult> Execute(TaskContext context, CancellationToken cancellationToken = default) {
            cancellation?.Cancel();
            return Task.FromResult<ITaskResult>(new TaskResult { Success = true });
        }

        public async ValueTask DisposeAsync() {
            await Task.Yield();
            lifetime.Disposed = true;
        }
    }

    public class EchoTask : ITask {
        public Task<ITaskResult> Execute(TaskContext context, CancellationToken cancellationToken = default) =>
            Task.FromResult<ITaskResult>(new TaskResult {
                Success = true,
                Data = new JsonObject {
                    ["taskId"] = context.TaskId,
                    ["attemptId"] = context.AttemptId,
                    ["input"] = context.Props?.DeepClone(),
                    ["canBeCanceled"] = cancellationToken.CanBeCanceled
                }
            });
    }

    public class ActivationFailureTask : ITask {
        public ActivationFailureTask() => throw new InvalidOperationException("Cannot activate");
        public Task<ITaskResult> Execute(TaskContext context, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }

    public class ExecutionFailureTask : ITask {
        public Task<ITaskResult> Execute(TaskContext context, CancellationToken cancellationToken = default) => throw new InvalidOperationException("Cannot execute");
    }

    public class CancellationTask(CancellationTokenSource cancellation) : ITask {
        public Task<ITaskResult> Execute(TaskContext context, CancellationToken cancellationToken = default) {
            cancellation.Cancel();
            cancellationToken.ThrowIfCancellationRequested();
            throw new InvalidOperationException("Cancellation was not propagated");
        }
    }
}
