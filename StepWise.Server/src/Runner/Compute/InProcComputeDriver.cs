using StepWise.Execution;

namespace StepWise.Server.Runner;

public record ExecutionAssignment(Guid Ticket);

public interface IComputeDriver {
    ComputeExecution Start(ExecutionAssignment assignment);
}

public abstract class ComputeExecution : IDisposable {
    public abstract Task Completion { get; }
    public abstract ValueTask RequestStopAsync();
    public abstract void Dispose();
}

public class InProcComputeDriver(IServiceScopeFactory scopes) : IComputeDriver {
    public ComputeExecution Start(ExecutionAssignment assignment) {
        var cancellation = new CancellationTokenSource();
        // A plugin may block synchronously before its first await; do not block the runner's renewal loop.
        var completion = Task.Run(async () => {
            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<ExecutionHost>().ExecuteAsync(assignment, cancellation.Token);
        }, CancellationToken.None);
        return new Execution(completion, cancellation);
    }
}

file class Execution(Task completion, CancellationTokenSource cancellation) : ComputeExecution {
    public override Task Completion => completion;
    public override ValueTask RequestStopAsync() => new(cancellation.CancelAsync());
    public override void Dispose() => cancellation.Dispose();
}
