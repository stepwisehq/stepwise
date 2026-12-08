using Microsoft.EntityFrameworkCore;
using StepWise.Data.Interceptors;
using StepWise.Data.Extensions;
using StepWise.Data.Models;

namespace StepWise.Services;

public record JobReceipt(int OrgId, string Kind, string Key, Guid ReceiptId);

public class JobService(StepWiseDbContext db) {
    private Task<DateTime> Now(CancellationToken cancellationToken) =>
        db.Database.SqlQuery<DateTime>($"SELECT clock_timestamp() AS \"Value\"").SingleAsync(cancellationToken);

    public async Task Schedule(int orgId, string kind, string key, CancellationToken cancellationToken = default) {
        db.Jobs.Add(new Job { OrgId = orgId, Kind = kind, Key = key });
        await db.SaveChangesAsync(cancellationToken);
    }

    public Task Delete(int orgId, string kind, string key, CancellationToken cancellationToken = default) =>
        db.Jobs.Where(job => job.OrgId == orgId && job.Kind == kind && job.Key == key).ExecuteDeleteAsync(cancellationToken);

    public async Task<JobReceipt?> Receive(string kind, TimeSpan visibility, CancellationToken cancellationToken = default) {
        await using var tx = await db.Database.UseExistingOrNewTransaction();
        var now = await Now(cancellationToken);
        var job = await db.Jobs.Where(job => job.Kind == kind && job.VisibleAt <= now)
            .OrderBy(job => job.VisibleAt).TagWith(UpdateTags.ForUpdateSkipLocked).FirstOrDefaultAsync(cancellationToken);
        if (job is null) return null;
        await db.Entry(job).ReloadAsync(cancellationToken);
        job.Reservation = Guid.NewGuid();
        job.VisibleAt = await Now(cancellationToken) + visibility;
        await db.SaveChangesAsync(cancellationToken);
        await (tx?.CommitAsync(cancellationToken) ?? Task.CompletedTask);
        return new(job.OrgId, job.Kind, job.Key, job.Reservation);
    }

    private async Task<Job?> Lock(JobReceipt receipt, CancellationToken cancellationToken) {
        var job = await db.Jobs.Where(job => job.Reservation == receipt.ReceiptId && job.OrgId == receipt.OrgId && job.Kind == receipt.Kind && job.Key == receipt.Key)
            .TagWith(UpdateTags.ForUpdate).SingleOrDefaultAsync(cancellationToken);
        if (job is not null) await db.Entry(job).ReloadAsync(cancellationToken);
        return job;
    }

    public async Task<bool> IsCurrentReceipt(JobReceipt receipt, CancellationToken cancellationToken = default) {
        var now = await Now(cancellationToken);
        return await db.Jobs.AsNoTracking().AnyAsync(job => job.OrgId == receipt.OrgId && job.Kind == receipt.Kind
            && job.Key == receipt.Key && job.Reservation == receipt.ReceiptId && job.VisibleAt > now, cancellationToken);
    }

    public async Task<bool> Renew(JobReceipt receipt, TimeSpan visibility, CancellationToken cancellationToken = default) {
        await using var tx = await db.Database.UseExistingOrNewTransaction();
        var job = await Lock(receipt, cancellationToken);
        var now = await Now(cancellationToken);
        if (job is null || job.Reservation != receipt.ReceiptId || job.VisibleAt <= now) return false;
        job.VisibleAt = now + visibility;
        await db.SaveChangesAsync(cancellationToken);
        await (tx?.CommitAsync(cancellationToken) ?? Task.CompletedTask);
        return true;
    }

    public async Task<bool> Acknowledge(JobReceipt receipt, CancellationToken cancellationToken = default) {
        await using var tx = await db.Database.UseExistingOrNewTransaction();
        var job = await Lock(receipt, cancellationToken);
        if (job is null || job.Reservation != receipt.ReceiptId || job.VisibleAt <= await Now(cancellationToken)) return false;
        db.Jobs.Remove(job);
        await db.SaveChangesAsync(cancellationToken);
        await (tx?.CommitAsync(cancellationToken) ?? Task.CompletedTask);
        return true;
    }
}
