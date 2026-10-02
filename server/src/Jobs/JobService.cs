using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using StepWise.Data.Extensions;
using StepWise.Data.Interceptors;
using StepWise.Data.Models;
using StepWise.Server;

namespace StepWise.Services;

public class JobService(IUserAccessor user, StepWiseDbContext db) {
    private ClaimsPrincipal User => user.User;


    public async Task Schedule(int orgId, string kind, string key) {
        db.Jobs.Add(new Job {
            OrgId = orgId,
            Kind = kind,
            Key = key
        });
        await db.SaveChangesAsync();
    }

    public async Task<List<Job>> Checkout(int limit = 1) {
        var nextVisibleAt = DateTime.UtcNow.AddSeconds(30);

        await using var tx = await db.Database.UseExistingOrNewTransaction();

        var jobs = await db.Jobs
            .Where(j =>
                j.VisibleAt <= DateTime.UtcNow)
            .TagWith(UpdateTags.ForUpdateSkipLocked)
            .Take(limit)
            .ToListAsync() ?? [];
        jobs.ForEach(j => { j.Reservation = Guid.NewGuid(); j.VisibleAt = nextVisibleAt; });

        await db.SaveChangesAsync();
        await (tx?.CommitAsync() ?? Task.CompletedTask);

        return jobs;
    }

    public async Task Delete(string key) {
        // var authResult = await auth.AuthorizeAsync(User, new OrgKey(orgId), JobOperations.Delete);
        // if (!authResult.Succeeded) throw new Exception("Unauthorized!");

        await db.Jobs.Where(j => j.Key == key).ExecuteDeleteAsync();
    }

    public async Task ChangeVisibility(int orgId, Guid jobId) {
        // var authResult = await auth.AuthorizeAsync(User, new OrgKey(orgId), JobOperations.Update);
        var nextVisibleAt = DateTime.UtcNow.AddSeconds(30);

        await using var tx = await db.Database.UseExistingOrNewTransaction();

        var job = await db.Jobs
            .Where(j => j.OrgId == orgId && j.Id == jobId)
            .TagWith(UpdateTags.ForUpdateSkipLocked)
            .SingleAsync();

        job.VisibleAt = nextVisibleAt;
        await db.SaveChangesAsync();
        await (tx?.CommitAsync() ?? Task.CompletedTask);
    }
}