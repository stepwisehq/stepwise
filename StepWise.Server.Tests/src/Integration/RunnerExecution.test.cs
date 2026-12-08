using System.Text.Json.Nodes;
using System.Data.Common;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using StepWise.Data.Models;
using StepWise.Execution;
using StepWise.Orchestration;
using StepWise.Orchestration.Tasks;
using StepWise.Server.Runner;

namespace StepWise.Server.Tests;

[CollectionDefinition(Name)]
public class RunnerExecutionCollection : ICollectionFixture<ServerIntegrationFixture> {
    public const string Name = "Runner execution";
}

[Collection(RunnerExecutionCollection.Name)]
public class RunnerExecutionTests(ServerIntegrationFixture fixture) {
    private IServiceProvider Services => fixture.Factory.Services;

    private async Task<Guid> Create(TaskStepSpec task) {
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<StepWiseDbContext>().Users
            .Where(user => user.Id == fixture.Authorization.OrganizationAUser.Id)
            .ExecuteUpdateAsync(update => update.SetProperty(user => user.SecurityStamp, Guid.NewGuid().ToString()));
        return await AuthorizationTestExecutions.CreateAsync(fixture.Factory, fixture.Authorization,
            fixture.Authorization.OrganizationAId, fixture.Authorization.OrganizationAUser, "runner-execution",
            new() { StartAt = "Task", Steps = { ["Task"] = task } });
    }

    private async Task<(Run Run, TaskStep Step)> Read(Guid runId) {
        await using var scope = Services.CreateAsyncScope();
        var run = await scope.ServiceProvider.GetRequiredService<StepWiseDbContext>().Runs
            .Include(run => run.Steps).SingleAsync(run => run.Id == runId);
        return (run, Assert.IsType<TaskStep>(Assert.Single(run.Steps)));
    }

    private void Configure(TimeSpan lease) {
        var options = Services.GetRequiredService<IOptions<RunnerOptions>>().Value;
        options.LeaseDuration = lease;
        options.RenewalInterval = TimeSpan.FromMilliseconds(100);
        options.RetryInterval = TimeSpan.FromMilliseconds(20);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Driver_OpaqueTicket_FetchesAssignmentOnceAndRejectsStaleAuthority(bool stale) {
        TicketTask.Context = null;
        TicketTask.Started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TicketTask.Release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Services.GetRequiredService<TaskRegistry>().Register<TicketTask>("ticket");
        var runId = await Create(new() {
            Task = "ticket", End = true,
            Parameters = new JsonObject { ["value"] = "fetched" }
        });
        TaskClaim claim;
        await using (var scope = Services.CreateAsyncScope())
            claim = Assert.IsType<TaskClaim>(await scope.ServiceProvider.GetRequiredService<TaskAttemptService>()
                .ClaimAsync(TimeSpan.FromSeconds(30)));

        using var lease = new AttemptLease(TimeSpan.FromSeconds(30), TimeProvider.System);
        var reports = Services.GetRequiredService<RunnerResultHandler>();
        var binding = reports.Bind(claim, lease);
        Assert.NotEqual(claim.AttemptId, binding.Ticket);
        if (stale) {
            await using var scope = Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<StepWiseDbContext>().Jobs
                .Where(job => job.Key == claim.TaskId.ToString()).ExecuteDeleteAsync();
        }

        var driver = Services.GetRequiredService<IComputeDriver>();
        using (var invalid = driver.Start(new(Guid.NewGuid())))
            await invalid.Completion.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Null(TicketTask.Context);

        var assignment = new ExecutionAssignment(binding.Ticket);
        using (var execution = driver.Start(assignment)) {
            try {
                if (stale) {
                    await execution.Completion.WaitAsync(TimeSpan.FromSeconds(10));
                    Assert.Null(TicketTask.Context);
                } else {
                    await TicketTask.Started.Task.WaitAsync(TimeSpan.FromSeconds(10));
                    var context = Assert.IsType<TaskContext>(TicketTask.Context);
                    Assert.Equal(claim.TaskId, context.TaskId);
                    Assert.Equal(binding.Ticket, context.AttemptId);
                    Assert.Equal("fetched", context.Props!["value"]!.GetValue<string>());
                }

                TicketTask.Context = null;
                using var replay = driver.Start(assignment);
                await replay.Completion.WaitAsync(TimeSpan.FromSeconds(10));
                Assert.Null(TicketTask.Context);
            } finally {
                TicketTask.Release.TrySetResult();
                await execution.Completion.WaitAsync(TimeSpan.FromSeconds(10));
            }
        }
        if (!stale) Assert.Equal(RunStatus.Succeeded, (await Read(runId)).Run.Status);
        if (stale) {
            await using var scope = Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<TaskAttemptService>().ReconcileAsync();
        }
    }

    [Fact]
    public async Task Runner_LongRunningTask_RenewsOwnershipAndWaitsUntilStoppedPluginExits() {
        Configure(TimeSpan.FromSeconds(2));
        BlockingTask.Reset();
        Services.GetRequiredService<TaskRegistry>().Register<BlockingTask>("blocking");
        var runId = await Create(new() { Task = "blocking", End = true });
        var processing = Services.GetRequiredService<RunnerService>().ProcessNextAsync(CancellationToken.None);
        try {
            await BlockingTask.Started.Task.WaitAsync(TimeSpan.FromSeconds(10));
            await Task.Delay(TimeSpan.FromSeconds(3));
            await using (var scope = Services.CreateAsyncScope()) {
                var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
                var job = await db.Jobs.SingleAsync();
                var now = await db.Database.SqlQuery<DateTime>($"SELECT clock_timestamp() AS \"Value\"").SingleAsync();
                Assert.True(job.VisibleAt > now);
                await scope.ServiceProvider.GetRequiredService<TaskAttemptService>().ReconcileAsync();
            }
            Assert.Equal(AttemptStatus.Active, (await Read(runId)).Step.AttemptStatus);
            using var client = fixture.Authorization.CreateClient(fixture.Factory, fixture.Authorization.OrganizationAUser);
            (await client.PostAsync($"/api/v1/orgs/{fixture.Authorization.OrganizationAId}/executions/{runId}/stop", null)).EnsureSuccessStatusCode();
            await BlockingTask.Cancelled.Task.WaitAsync(TimeSpan.FromSeconds(10));
            Assert.False(processing.IsCompleted);
        } finally {
            BlockingTask.Release.TrySetResult();
            await processing.WaitAsync(TimeSpan.FromSeconds(10));
        }
        var state = await Read(runId);
        Assert.Equal(AttemptStatus.Cancelled, state.Step.AttemptStatus);
        Assert.Equal(RunStatus.Failed, state.Run.Status);
    }

    [Fact]
    public async Task Host_LostCommitAcknowledgement_RetriesSameResultWithoutExecutingPluginAgain() {
        Configure(TimeSpan.FromMilliseconds(200));
        CountingTask.Executions = 0;
        Services.GetRequiredService<TaskRegistry>().Register<CountingTask>("counting");
        var runId = await Create(new() { Task = "counting", End = true });
        var fault = new CommitFault(runId);
        var log = new DeliveryLog();
        await using var factory = new ReportingFaultFactory(fixture.ConnectionString, fault, log);
        var services = factory.Services;
        var options = services.GetRequiredService<IOptions<RunnerOptions>>().Value;
        options.LeaseDuration = TimeSpan.FromSeconds(2);
        options.RenewalInterval = TimeSpan.FromMilliseconds(100);
        options.RetryInterval = TimeSpan.FromMilliseconds(20);
        services.GetRequiredService<TaskRegistry>().Register<CountingTask>("counting");

        await services.GetRequiredService<RunnerService>().ProcessNextAsync(CancellationToken.None)
            .WaitAsync(TimeSpan.FromSeconds(10));

        Assert.True(fault.Fired);
        Assert.Contains(ReportDisposition.AlreadyCommitted, log.Dispositions);
        Assert.Equal(1, CountingTask.Executions);
        Assert.Equal(RunStatus.Succeeded, (await Read(runId)).Run.Status);
    }

    [Fact]
    public async Task Runner_Worker_WaitsForCleanupBeforeNextJobAndPreservesCommittedResultOnCleanupFailure() {
        Configure(TimeSpan.FromSeconds(2));
        CleanupTask.Started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        CleanupTask.Release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        CleanupDependency.DisposalOrder.Clear();
        var runId = await Create(new() { Task = "cleanup", End = true });
        await using var factory = new ReportingFaultFactory(fixture.ConnectionString, new(Guid.Empty), new());
        var services = factory.Services;
        services.GetRequiredService<TaskRegistry>().Register<CleanupTask>("cleanup");
        services.GetRequiredService<TaskRegistry>().Register<CountingTask>("counting");
        services.GetRequiredService<IOptions<RunnerOptions>>().Value.PollInterval = TimeSpan.FromMilliseconds(20);
        using var stopping = new CancellationTokenSource();
        var worker = services.GetRequiredService<RunnerService>().WorkerAsync(stopping.Token);
        try {
            await CleanupTask.Started.Task.WaitAsync(TimeSpan.FromSeconds(10));
            Assert.Equal<string>(["plugin"], CleanupDependency.DisposalOrder);
            Assert.Equal(RunStatus.Succeeded, (await Read(runId)).Run.Status);

            var nextRunId = await Create(new() { Task = "counting", End = true });
            await Task.Delay(TimeSpan.FromMilliseconds(200));
            Assert.Equal(AttemptStatus.None, (await Read(nextRunId)).Step.AttemptStatus);
            Assert.False(worker.IsCompleted);

            CleanupTask.Release.TrySetResult();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            while ((await Read(nextRunId)).Run.Status != RunStatus.Succeeded)
                await Task.Delay(TimeSpan.FromMilliseconds(20), timeout.Token);
        } finally {
            CleanupTask.Release.TrySetResult();
            await stopping.CancelAsync();
            await worker.WaitAsync(TimeSpan.FromSeconds(10));
        }
        Assert.Equal<string>(["plugin", "dependency"], CleanupDependency.DisposalOrder);
        Assert.Equal(RunStatus.Succeeded, (await Read(runId)).Run.Status);
    }

    [Fact]
    public async Task Runner_UnpersistableReport_EndsRenewalEvenWhileCleanupIsBlocked() {
        CleanupTask.Started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        CleanupTask.Release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        CleanupTask.Executions = 0;
        var runId = await Create(new() { Task = "cleanup", End = true });
        var fault = new CommitFault(runId, permanent: true);
        await using var factory = new ReportingFaultFactory(fixture.ConnectionString, fault, new());
        var services = factory.Services;
        var options = services.GetRequiredService<IOptions<RunnerOptions>>().Value;
        options.LeaseDuration = TimeSpan.FromSeconds(30);
        options.RenewalInterval = TimeSpan.FromMilliseconds(100);
        services.GetRequiredService<TaskRegistry>().Register<CleanupTask>("cleanup");
        var processing = services.GetRequiredService<RunnerService>().ProcessNextAsync(CancellationToken.None);
        try {
            await CleanupTask.Started.Task.WaitAsync(TimeSpan.FromSeconds(10));
            Assert.True(fault.Fired);
            Assert.Equal(AttemptStatus.Active, (await Read(runId)).Step.AttemptStatus);
            // Keep startup independent of CI speed, then leave time for an incorrectly active renewal to extend the lease.
            await using (var scope = services.CreateAsyncScope()) {
                var taskId = (await Read(runId)).Step.Id.ToString();
                var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
                var now = await db.Database.SqlQuery<DateTime>($"SELECT clock_timestamp() AS \"Value\"").SingleAsync();
                var expiresAt = now.AddSeconds(2);
                var updated = await db.Jobs
                    .Where(job => job.Key == taskId)
                    .ExecuteUpdateAsync(update => update.SetProperty(job => job.VisibleAt, expiresAt));
                Assert.Equal(1, updated);
            }

            // A renewal already in flight can still restore one full lease after abandonment.
            var deadline = DateTime.UtcNow + options.LeaseDuration + TimeSpan.FromSeconds(10);
            AttemptStatus status;
            do {
                await using var scope = services.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<TaskAttemptService>().ReconcileAsync();
                status = (await Read(runId)).Step.AttemptStatus;
                if (status == AttemptStatus.Lost) break;
                await Task.Delay(TimeSpan.FromMilliseconds(50));
            } while (DateTime.UtcNow < deadline);
            Assert.True(status == AttemptStatus.Lost,
                $"Expected the unreported attempt to expire while cleanup remained blocked, but it was {status}.");
            Assert.False(processing.IsCompleted);
        } finally {
            CleanupTask.Release.TrySetResult();
            await processing.WaitAsync(TimeSpan.FromSeconds(10));
        }
        await services.GetRequiredService<RunnerService>().ProcessNextAsync(CancellationToken.None);
        Assert.Equal(1, CleanupTask.Executions);
    }

    [Fact]
    public async Task Runner_HttpTask_ExecutesNormalWorkflowAndPersistsResponse() {
        Configure(TimeSpan.FromSeconds(30));
        new HttpReqPlugin().Activate(new PluginHost(Services.GetRequiredService<TaskRegistry>()));
        var endpointBuilder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { EnvironmentName = "RunnerSmoke", ContentRootPath = Path.GetTempPath() });
        endpointBuilder.Configuration.Sources.Clear();
        await using var endpoint = endpointBuilder.Build();
        endpoint.Urls.Add("http://127.0.0.1:0");
        endpoint.MapGet("/", () => new { message = "runner-smoke" });
        await endpoint.StartAsync();
        var runId = await Create(new() {
            Task = "HttpReq", End = true,
            Parameters = new JsonObject {
                ["method"] = "GET", ["url"] = endpoint.Urls.Single(), ["captureData"] = true
            }
        });
        await Services.GetRequiredService<RunnerService>().ProcessNextAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(15));
        var state = await Read(runId);
        Assert.Equal(RunStatus.Succeeded, state.Run.Status);
        Assert.Equal(AttemptStatus.Succeeded, state.Step.AttemptStatus);
        Assert.Equal("runner-smoke", state.Step.TaskOutput!["responseData"]!["message"]!.GetValue<string>());
        await endpoint.StopAsync();
    }

    private class ReportingFaultFactory(string connectionString, CommitFault fault, DeliveryLog log)
        : CustomWebApplicationFactory<Program>(connectionString) {
        protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder) {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services => {
                services.ConfigureDbContext<StepWiseDbContext>(options => options.AddInterceptors(fault));
                services.AddSingleton<ILogger<AttemptReportDelivery>>(log);
                services.AddScoped<CleanupDependency>();
            });
        }
    }

    private class CommitFault(Guid runId, bool permanent = false) : DbTransactionInterceptor {
        private bool IsTarget(TransactionEventData eventData) => eventData.Context?.ChangeTracker.Entries<TaskStep>()
            .Any(entry => entry.Entity.RunId == runId && entry.Entity.AttemptStatus == AttemptStatus.Succeeded) == true;

        public override ValueTask<InterceptionResult> TransactionCommittingAsync(DbTransaction transaction, TransactionEventData eventData,
            InterceptionResult result, CancellationToken cancellationToken = default) {
            if (!permanent || !IsTarget(eventData)) return ValueTask.FromResult(result);
            Fired = true;
            throw new InvalidOperationException("The result cannot be persisted");
        }
        public bool Fired { get; private set; }
        public override async Task TransactionCommittedAsync(DbTransaction transaction, TransactionEndEventData eventData,
            CancellationToken cancellationToken = default) {
            if (permanent || Fired || !IsTarget(eventData)) return;
            Fired = true;
            await Task.Delay(TimeSpan.FromMilliseconds(300), cancellationToken);
            throw new IOException("Acknowledgement lost after commit");
        }
    }

    private class DeliveryLog : ILogger<AttemptReportDelivery> {
        public List<ReportDisposition> Dispositions { get; } = [];
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) {
            if (state is IEnumerable<KeyValuePair<string, object?>> values
                && values.FirstOrDefault(value => value.Key == "Disposition").Value is ReportDisposition disposition)
                Dispositions.Add(disposition);
        }
    }

    public class CleanupDependency : IDisposable {
        public static List<string> DisposalOrder { get; } = [];
        private bool disposed;
        public void UseDuringPluginCleanup() {
            ObjectDisposedException.ThrowIf(disposed, this);
            DisposalOrder.Add("plugin");
        }
        public void Dispose() {
            disposed = true;
            DisposalOrder.Add("dependency");
        }
    }

    public class CleanupTask(CleanupDependency dependency) : ITask, IAsyncDisposable {
        public static int Executions;
        public static TaskCompletionSource Started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public static TaskCompletionSource Release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Task<ITaskResult> Execute(TaskContext context, CancellationToken cancellationToken = default) {
            Interlocked.Increment(ref Executions);
            return Task.FromResult<ITaskResult>(new TaskResult { Success = true });
        }
        public async ValueTask DisposeAsync() {
            dependency.UseDuringPluginCleanup();
            Started.TrySetResult();
            await Release.Task;
            throw new InvalidOperationException("Plugin cleanup failed");
        }
    }

    public class TicketTask : ITask {
        public static TaskContext? Context;
        public static TaskCompletionSource Started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public static TaskCompletionSource Release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public async Task<ITaskResult> Execute(TaskContext context, CancellationToken cancellationToken = default) {
            Context = context;
            Started.TrySetResult();
            await Release.Task;
            return new TaskResult { Success = true };
        }
    }

    public class CountingTask : ITask {
        public static int Executions;
        public Task<ITaskResult> Execute(TaskContext context, CancellationToken cancellationToken = default) {
            Interlocked.Increment(ref Executions);
            return Task.FromResult<ITaskResult>(new TaskResult { Success = true });
        }
    }

    public class BlockingTask : ITask {
        public static TaskCompletionSource Started = Signal();
        public static TaskCompletionSource Cancelled = Signal();
        public static TaskCompletionSource Release = Signal();
        private static TaskCompletionSource Signal() => new(TaskCreationOptions.RunContinuationsAsynchronously);
        public static void Reset() { Started = Signal(); Cancelled = Signal(); Release = Signal(); }

        public async Task<ITaskResult> Execute(TaskContext context, CancellationToken cancellationToken = default) {
            using var registration = cancellationToken.Register(() => Cancelled.TrySetResult());
            Started.TrySetResult();
            await Release.Task;
            return new TaskResult { Success = true };
        }
    }
}
