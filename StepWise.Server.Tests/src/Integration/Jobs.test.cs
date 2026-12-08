using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StepWise.Data.Models;
using StepWise.Services;

namespace StepWise.Server.Tests;

[Collection(RunnerLifecycleCollection.Name)]
public class JobsTests(ServerIntegrationFixture fixture) {
    [Fact]
    public async Task Redelivery_StaleTrackedReceiptCannotRenewOrAcknowledge_AndAcknowledgementRollsBack() {
        var kind = $"receipt-test-{Guid.NewGuid()}";
        var orgId = fixture.Authorization.OrganizationAId;
        await using var first = fixture.Factory.Services.CreateAsyncScope();
        var db = first.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var jobs = first.ServiceProvider.GetRequiredService<JobService>();
        await jobs.Schedule(orgId, kind, "message");
        var stale = Assert.IsType<JobReceipt>(await jobs.Receive(kind, TimeSpan.FromMinutes(1)));
        await using var second = fixture.Factory.Services.CreateAsyncScope();
        var otherDb = second.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var otherJobs = second.ServiceProvider.GetRequiredService<JobService>();
        await otherDb.Jobs.Where(job => job.OrgId == orgId && job.Kind == kind && job.Key == stale.Key)
            .ExecuteUpdateAsync(update => update.SetProperty(job => job.VisibleAt, DateTime.UtcNow.AddMinutes(-1)));
        Assert.False(await jobs.IsCurrentReceipt(stale));
        Assert.False(await jobs.Renew(stale, TimeSpan.FromMinutes(1)));
        var current = Assert.IsType<JobReceipt>(await otherJobs.Receive(kind, TimeSpan.FromMinutes(1)));
        Assert.NotEqual(stale.ReceiptId, current.ReceiptId);
        Assert.True(await jobs.IsCurrentReceipt(current));
        Assert.False(await jobs.IsCurrentReceipt(stale));
        Assert.False(await jobs.Renew(stale, TimeSpan.FromMinutes(1)));
        Assert.False(await jobs.Acknowledge(stale));
        await using (var tx = await otherDb.Database.BeginTransactionAsync()) {
            Assert.True(await otherJobs.Acknowledge(current));
            await tx.RollbackAsync();
        }
        otherDb.ChangeTracker.Clear();
        Assert.True(await otherJobs.Renew(current, TimeSpan.FromMinutes(1)));
        Assert.True(await otherJobs.Acknowledge(current));
        Assert.False(await jobs.IsCurrentReceipt(current));
        Assert.False(await db.Jobs.AnyAsync(job => job.OrgId == orgId && job.Kind == kind && job.Key == stale.Key));
    }
}
