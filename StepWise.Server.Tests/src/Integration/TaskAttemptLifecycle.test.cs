using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StepWise.Data.Models;
using StepWise.Execution;
using StepWise.Orchestration;

namespace StepWise.Server.Tests;

[CollectionDefinition(Name)]
public class RunnerLifecycleCollection : ICollectionFixture<ServerIntegrationFixture> {
    public const string Name = "Runner lifecycle";
}

[Collection(RunnerLifecycleCollection.Name)]
public class TaskAttemptLifecycleTests(ServerIntegrationFixture fixture) {
    private async Task<T> Operation<T>(Func<TaskAttemptService, Task<T>> operation) {
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        return await operation(scope.ServiceProvider.GetRequiredService<TaskAttemptService>());
    }

    private async Task<Guid> Create(TaskStepSpec? task = null) =>
        await AuthorizationTestExecutions.CreateAsync(fixture.Factory, fixture.Authorization,
            fixture.Authorization.OrganizationAId, fixture.Authorization.OrganizationAUser, "attempt-lifecycle",
            new() { StartAt = "Task", Steps = { ["Task"] = task ?? new() { Task = "TestTask", End = true } } });

    private async Task<TaskClaim> Claim() => Assert.IsType<TaskClaim>(await Operation(service => service.ClaimAsync(TimeSpan.FromMinutes(1))));

    private async Task<(Run Run, TaskStep Task, int Jobs)> Read(Guid runId) {
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var run = await db.Runs.Include(run => run.Steps).SingleAsync(run => run.Id == runId);
        var task = Assert.IsType<TaskStep>(Assert.Single(run.Steps));
        return (run, task, await db.Jobs.CountAsync(job => job.Key == task.Id.ToString()));
    }

    [Fact]
    public async Task Claim_ConcurrentRunners_OnlyOneOwnsTaskAndDuplicateCompletionDoesNotAdvanceAgain() {
        var runId = await Create();
        var claims = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => Operation(service => service.ClaimAsync(TimeSpan.FromMinutes(1)))));
        var claim = Assert.Single(claims.OfType<TaskClaim>());
        Assert.Equal(runId, claim.RunId);
        var result = new TaskResult { Success = true, Data = JsonValue.Create("done") };
        Assert.Equal(ReportDisposition.Accepted, await Operation(service => service.CompleteAsync(claim, result)));
        Assert.Equal(ReportDisposition.AlreadyCommitted, await Operation(service => service.CompleteAsync(claim, result)));
        Assert.Equal(LeaseRenewalStatus.Terminal, await Operation(service => service.RenewAsync(claim, TimeSpan.FromMinutes(1))));
        var state = await Read(runId);
        Assert.Equal(RunStatus.Succeeded, state.Run.Status);
        Assert.Equal(AttemptStatus.Succeeded, state.Task.AttemptStatus);
        Assert.Equal(0, state.Jobs);
    }

    [Fact]
    public async Task Claim_LockedFirstRun_DoesNotBlockIndependentRun() {
        var firstRun = await Create();
        var secondRun = await Create();
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        await using var tx = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlAsync($"SELECT id FROM wf_runs WHERE id = {firstRun} FOR UPDATE");
        var pending = Operation(service => service.ClaimAsync(TimeSpan.FromMinutes(1)));
        var claim = Assert.IsType<TaskClaim>(await pending.WaitAsync(TimeSpan.FromSeconds(10)));
        Assert.Equal(secondRun, claim.RunId);
        await tx.RollbackAsync();
        await Operation(service => service.CompleteAsync(claim, new() { Success = true }));
        using var client = fixture.Authorization.CreateClient(fixture.Factory, fixture.Authorization.OrganizationAUser);
        (await client.PostAsync($"/api/v1/orgs/{claim.OrgId}/executions/{firstRun}/stop", null)).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Claim_DuplicateQueueMessage_DoesNotInvalidateActiveAttempt() {
        var runId = await Create();
        var claim = await Claim();
        await using (var scope = fixture.Factory.Services.CreateAsyncScope()) {
            await scope.ServiceProvider.GetRequiredService<StepWise.Services.JobService>()
                .Schedule(claim.OrgId, "task", claim.TaskId.ToString());
        }

        Assert.Null(await Operation(service => service.ClaimAsync(TimeSpan.FromMinutes(1))));
        Assert.Equal(AttemptStatus.Active, (await Read(runId)).Task.AttemptStatus);
        Assert.Equal(ReportDisposition.Accepted, await Operation(service => service.CompleteAsync(claim, new() { Success = true })));
        var state = await Read(runId);
        Assert.Equal(RunStatus.Succeeded, state.Run.Status);
        Assert.Equal(0, state.Jobs);
    }

    [Fact]
    public async Task Completion_NextTask_SchedulesOnceAndAcknowledgesDuplicate() {
        var runId = await AuthorizationTestExecutions.CreateAsync(fixture.Factory, fixture.Authorization,
            fixture.Authorization.OrganizationAId, fixture.Authorization.OrganizationAUser, "task-handoff",
            new() {
                StartAt = "First",
                Steps = {
                    ["First"] = new TaskStepSpec { Task = "TestTask", Next = "Second" },
                    ["Second"] = new TaskStepSpec { Task = "TestTask", End = true }
                }
            });
        var first = await Claim();
        Assert.Equal(runId, first.RunId);
        var result = new TaskResult { Success = true };
        Assert.Equal(ReportDisposition.Accepted, await Operation(service => service.CompleteAsync(first, result)));
        Assert.Equal(ReportDisposition.AlreadyCommitted, await Operation(service => service.CompleteAsync(first, result)));

        var second = await Claim();
        Assert.Equal(runId, second.RunId);
        Assert.NotEqual(first.TaskId, second.TaskId);
        await using (var scope = fixture.Factory.Services.CreateAsyncScope()) {
            var job = Assert.Single(await scope.ServiceProvider.GetRequiredService<StepWiseDbContext>().Jobs.ToListAsync());
            Assert.Equal(second.TaskId.ToString(), job.Key);
        }

        Assert.Equal(ReportDisposition.Accepted, await Operation(service => service.CompleteAsync(second, result)));
        await using var finalScope = fixture.Factory.Services.CreateAsyncScope();
        var db = finalScope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        Assert.Equal(RunStatus.Succeeded, (await db.Runs.SingleAsync(run => run.Id == runId)).Status);
        Assert.Empty(await db.Jobs.ToListAsync());
    }

    [Fact]
    public async Task Completion_AfterStop_RejectsResultWithoutChangingCancellation() {
        var runId = await Create();
        var claim = await Claim();
        using var client = fixture.Authorization.CreateClient(fixture.Factory, fixture.Authorization.OrganizationAUser);
        (await client.PostAsync($"/api/v1/orgs/{claim.OrgId}/executions/{runId}/stop", null)).EnsureSuccessStatusCode();
        Assert.Equal(ReportDisposition.Rejected, await Operation(service => service.CompleteAsync(claim, new() { Success = true })));
        Assert.Equal(LeaseRenewalStatus.Rejected, await Operation(service => service.RenewAsync(claim, TimeSpan.FromMinutes(1))));
        var state = await Read(runId);
        Assert.Equal(RunStatus.Failed, state.Run.Status);
        Assert.Equal(AttemptStatus.Cancelled, state.Task.AttemptStatus);
    }

    [Theory]
    [InlineData("expired")]
    [InlineData("replaced")]
    [InlineData("missing")]
    public async Task InvalidReceipt_ReconciliationRecordsLossAndNeverReplaysTask(string state) {
        var runId = await Create();
        var claim = await Claim();
        await using (var scope = fixture.Factory.Services.CreateAsyncScope()) {
            var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
            var jobs = db.Jobs.Where(job => job.OrgId == claim.OrgId && job.Kind == "task" && job.Key == claim.TaskId.ToString());
            if (state == "missing") await jobs.ExecuteDeleteAsync();
            else if (state == "replaced") await jobs.ExecuteUpdateAsync(update => update.SetProperty(job => job.Reservation, Guid.NewGuid()));
            else await jobs.ExecuteUpdateAsync(update => update.SetProperty(job => job.VisibleAt, DateTime.UtcNow.AddMinutes(-1)));
        }
        await Assert.ThrowsAsync<InvalidOperationException>(() => Operation(service => service.PrepareAsync(claim)));
        Assert.Equal(ReportDisposition.Rejected, await Operation(service => service.CompleteAsync(claim, new() { Success = true })));
        await Operation(async service => { await service.ReconcileAsync(); return true; });
        Assert.Null(await Operation(service => service.ClaimAsync(TimeSpan.FromMinutes(1))));
        Assert.Equal(ReportDisposition.Rejected, await Operation(service => service.CompleteAsync(claim, new() { Success = true })));
        var observed = await Read(runId);
        Assert.Equal(claim.AttemptId, observed.Task.Token);
        Assert.Equal(AttemptStatus.Lost, observed.Task.AttemptStatus);
        Assert.Equal(RunStatus.Failed, observed.Run.Status);
        Assert.Equal("StepWise.ExecutionLost", observed.Run.ErrorCode);
        Assert.Equal("StepWise.ExecutionLost", observed.Task.Error);
        Assert.Equal(0, observed.Jobs);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Completion_InvalidSuccessOutput_PreservesExecutorOutcomeAndDoesNotPoisonDelivery(bool success) {
        var runId = await Create(new() { Task = "TestTask", End = true, OutputPath = "$[" });
        var claim = await Claim();
        var result = new TaskResult { Success = success, Data = JsonValue.Create("evidence"), Error = success ? null : "TaskFailure" };
        Assert.Equal(ReportDisposition.Accepted, await Operation(service => service.CompleteAsync(claim, result)));
        var state = await Read(runId);
        Assert.Equal(RunStatus.Failed, state.Run.Status);
        Assert.Equal(success ? AttemptStatus.Succeeded : AttemptStatus.Failed, state.Task.AttemptStatus);
        Assert.Equal("evidence", state.Task.TaskOutput!.GetValue<string>());
        Assert.Equal(success ? "StepWise.WorkflowEngineFailure" : null, state.Run.ErrorCode);
        Assert.Equal(0, state.Jobs);
    }
}
