using Microsoft.EntityFrameworkCore;
using StepWise.Data.Interceptors;
using StepWise.Data.Models;
using StepWise.Execution;
using StepWise.Services;

namespace StepWise.Orchestration;

public record TaskClaim(int OrgId, Guid RunId, Guid TaskId, Guid AttemptId, Guid AuthorId);
public enum LeaseRenewalStatus { Active, Terminal, Rejected }
public enum ReportDisposition { Accepted, AlreadyCommitted, Rejected }

public class TaskAttemptService(StepWiseDbContext db, JobService jobs) {
    private async Task<Run?> LockRun(int orgId, Guid runId, CancellationToken cancellationToken, bool skipLocked = false) {
        var lockedRunId = await db.Runs.Where(run => run.OrgId == orgId && run.Id == runId)
            .TagWith(skipLocked ? UpdateTags.ForUpdateSkipLocked : UpdateTags.ForUpdate)
            .Select(run => (Guid?)run.Id)
            .SingleOrDefaultAsync(cancellationToken);
        if (lockedRunId is null) return null;

        var run = await db.Runs
            .Include(run => run.Workflow)
            .Include(run => run.Data)
            .Include(run => run.Steps).ThenInclude(step => step.Inputs)
            .SingleAsync(run => run.Id == runId && run.OrgId == orgId, cancellationToken);
        run.Init();

        return run;
    }

    private static JobReceipt Receipt(TaskStep task) =>
        new(task.OrgId, "task", task.Id.ToString(), task.Token!.Value);

    private static TaskStep? Matching(Run? run, TaskClaim claim) =>
        run?.AuthorId == claim.AuthorId
            ? run.Steps.OfType<TaskStep>().SingleOrDefault(task =>
                task.Id == claim.TaskId && task.Token == claim.AttemptId)
            : null;

    private static bool Eligible(Run? run, TaskStep? task) =>
        run?.Status == RunStatus.Running
        && task is not null
        && run.CurrentStepId == task.Id
        && task.Status == StepStatus.Running;

    public async Task<TaskClaim?> ClaimAsync(TimeSpan leaseDuration, CancellationToken cancellationToken = default) {
        for (var receiveCount = 0; receiveCount < 64; receiveCount++) {
            db.ChangeTracker.Clear();

            var receipt = await jobs.Receive("task", leaseDuration, cancellationToken);
            if (receipt is null) return null;
            if (!Guid.TryParse(receipt.Key, out var taskId)) continue;

            var claim = await TryActivateAsync(receipt, taskId, leaseDuration, cancellationToken);
            if (claim is not null) return claim;
        }

        return null;
    }

    private async Task<TaskClaim?> TryActivateAsync(JobReceipt receipt, Guid taskId, TimeSpan leaseDuration, CancellationToken cancellationToken) {
        var taskLocation = await db.RunSteps.AsNoTracking()
            .Where(step => step.OrgId == receipt.OrgId && step.Id == taskId)
            .Select(step => new { step.RunId })
            .SingleOrDefaultAsync(cancellationToken);
        if (taskLocation is null) return null;

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var run = await LockRun(receipt.OrgId, taskLocation.RunId, cancellationToken, skipLocked: true);
        if (run is null) return null;

        var task = run.Steps.OfType<TaskStep>().SingleOrDefault(task => task.Id == taskId);
        if (Eligible(run, task) && task!.AttemptStatus == AttemptStatus.Active) {
            if (await jobs.IsCurrentReceipt(Receipt(task), cancellationToken)) {
                await jobs.Acknowledge(receipt, cancellationToken);
            } else {
                Lose(run, task);
                await jobs.Delete(receipt.OrgId, "task", receipt.Key, cancellationToken);
            }
        } else if (Eligible(run, task) && task!.AttemptStatus == AttemptStatus.None && task.Token is null) {
            if (!await jobs.Renew(receipt, leaseDuration, cancellationToken)) return null;

            task.Token = receipt.ReceiptId;
            task.AttemptStatus = AttemptStatus.Active;

            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new(receipt.OrgId, run.Id, task.Id, task.Token.Value, run.AuthorId);
        } else {
            await jobs.Acknowledge(receipt, cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return null;
    }

    private static void Lose(Run run, TaskStep task) {
        task.HandleResult(new TaskResult {
            Success = false,
            Error = "StepWise.ExecutionLost",
            Cause = "Execution lease expired; the task will not be replayed."
        });
        task.AttemptStatus = AttemptStatus.Lost;
        task.End(StepStatus.Failed);
        run.MarkFailed("StepWise.ExecutionLost", "Execution lease expired; external side effects may have occurred.");
    }

    public async Task<PreparedAttempt> PrepareAsync(TaskClaim claim, CancellationToken cancellationToken = default) {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var run = await LockRun(claim.OrgId, claim.RunId, cancellationToken);
        var task = Matching(run, claim);
        if (!Eligible(run, task)
            || task!.AttemptStatus != AttemptStatus.Active
            || !await jobs.IsCurrentReceipt(Receipt(task), cancellationToken))
            throw new InvalidOperationException("Attempt no longer owns execution authority.");

        var taskSpec = (TaskStepSpec)task!.Spec;
        var input = run!.Data.Find(data => data.InputStepId == task.Id)?.Data;
        await transaction.CommitAsync(cancellationToken);

        return new(task.Id, claim.AttemptId, taskSpec.Task, taskSpec.RenderInput(input, run.GetContextSet(new()))?.DeepClone());
    }

    public async Task<LeaseRenewalStatus> RenewAsync(TaskClaim claim, TimeSpan leaseDuration, CancellationToken cancellationToken = default) {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var runId = await db.Runs.Where(run => run.OrgId == claim.OrgId && run.Id == claim.RunId)
            .TagWith(UpdateTags.ForUpdate)
            .Select(run => (Guid?)run.Id)
            .SingleOrDefaultAsync(cancellationToken);
        if (runId is null) return LeaseRenewalStatus.Rejected;

        var task = await db.RunSteps.OfType<TaskStep>()
            .Where(task => task.OrgId == claim.OrgId
                && task.RunId == claim.RunId
                && task.Id == claim.TaskId
                && task.Token == claim.AttemptId)
            .Select(task => new { task.Id, task.Status, task.AttemptStatus })
            .SingleOrDefaultAsync(cancellationToken);
        var runState = await db.Runs.Where(run => run.OrgId == claim.OrgId && run.Id == claim.RunId)
            .Select(run => new { run.Status, run.CurrentStepId, run.AuthorId })
            .SingleAsync(cancellationToken);

        if (task is null || runState.AuthorId != claim.AuthorId) return LeaseRenewalStatus.Rejected;
        if (task.AttemptStatus is AttemptStatus.Succeeded or AttemptStatus.Failed) return LeaseRenewalStatus.Terminal;

        if (runState.Status != RunStatus.Running
            || runState.CurrentStepId != task.Id
            || task.Status != StepStatus.Running
            || task.AttemptStatus != AttemptStatus.Active)
            return LeaseRenewalStatus.Rejected;

        var receipt = new JobReceipt(claim.OrgId, "task", task.Id.ToString(), claim.AttemptId);
        if (!await jobs.Renew(receipt, leaseDuration, cancellationToken)) return LeaseRenewalStatus.Rejected;

        await transaction.CommitAsync(cancellationToken);
        return LeaseRenewalStatus.Active;
    }

    public Task<ReportDisposition> CompleteAsync(TaskClaim claim, TaskResult result, CancellationToken cancellationToken = default) =>
        Complete(claim, result, null, cancellationToken);

    private async Task<ReportDisposition> Complete(TaskClaim claim, TaskResult result, string? engineError, CancellationToken cancellationToken) {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var run = await LockRun(claim.OrgId, claim.RunId, cancellationToken);
        var task = Matching(run, claim);
        if (task?.AttemptStatus is AttemptStatus.Succeeded or AttemptStatus.Failed)
            return ReportDisposition.AlreadyCommitted;

        if (!Eligible(run, task)
            || task!.AttemptStatus != AttemptStatus.Active
            || !await jobs.IsCurrentReceipt(Receipt(task), cancellationToken))
            return ReportDisposition.Rejected;

        task!.HandleResult(result);
        task.AttemptStatus = result.Success ? AttemptStatus.Succeeded : AttemptStatus.Failed;

        if (engineError is not null) {
            task.End(result.Success ? StepStatus.Succeeded : StepStatus.Failed);
            run!.FailEngine(engineError);
        } else {
            RunReport report;
            try {
                report = await run!.Execute(new());
            } catch (Exception exception) when (exception is not OperationCanceledException and not System.Data.Common.DbException) {
                await transaction.RollbackAsync(cancellationToken);
                db.ChangeTracker.Clear();
                await transaction.DisposeAsync();
                return await Complete(claim, result, exception.Message, cancellationToken);
            }

            if (!await jobs.Acknowledge(Receipt(task), cancellationToken)) return ReportDisposition.Rejected;
            await OrchestrationService.ApplyReportAsync(claim.OrgId, report, jobs, cancellationToken);
        }

        if (engineError is not null) {
            if (!await jobs.Acknowledge(Receipt(task), cancellationToken)) return ReportDisposition.Rejected;
            await jobs.Delete(claim.OrgId, "task", task.Id.ToString(), cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ReportDisposition.Accepted;
    }

    public async Task ReconcileAsync(CancellationToken cancellationToken = default) {
        var candidates = await db.RunSteps.OfType<TaskStep>().AsNoTracking()
            .Where(task => task.AttemptStatus == AttemptStatus.Active)
            .Select(task => new { task.OrgId, task.RunId, task.Id })
            .ToListAsync(cancellationToken);

        foreach (var candidate in candidates) {
            db.ChangeTracker.Clear();

            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            var runState = await db.Runs.Where(run => run.OrgId == candidate.OrgId && run.Id == candidate.RunId)
                .TagWith(UpdateTags.ForUpdateSkipLocked)
                .Select(run => new { run.Id, run.Status, run.CurrentStepId })
                .SingleOrDefaultAsync(cancellationToken);
            if (runState is null
                || runState.Status != RunStatus.Running
                || runState.CurrentStepId != candidate.Id)
                continue;

            var taskState = await db.RunSteps.OfType<TaskStep>()
                .Where(task => task.OrgId == candidate.OrgId
                    && task.RunId == candidate.RunId
                    && task.Id == candidate.Id)
                .Select(task => new { task.Status, task.AttemptStatus, task.Token })
                .SingleOrDefaultAsync(cancellationToken);
            if (taskState is null
                || taskState.Status != StepStatus.Running
                || taskState.AttemptStatus != AttemptStatus.Active)
                continue;

            var receipt = new JobReceipt(candidate.OrgId, "task", candidate.Id.ToString(), taskState.Token!.Value);
            if (await jobs.IsCurrentReceipt(receipt, cancellationToken)) continue;

            var run = await LockRun(candidate.OrgId, candidate.RunId, cancellationToken);
            var task = run!.Steps.OfType<TaskStep>().Single(task => task.Id == candidate.Id);
            Lose(run, task);

            await jobs.Delete(task.OrgId, "task", task.Id.ToString(), cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
    }
}
