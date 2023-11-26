using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using StepWise.Authorization;
using StepWise.Data.Extensions;
using StepWise.Data.Interceptors;
using StepWise.Data.Models;
using StepWise.Server;

namespace StepWise.Services;

public class JobService(IUserAccesor user, IAuthorizationService auth, StepWiseDbContext db) {
    private readonly IAuthorizationService _auth = auth;
    private ClaimsPrincipal User => user.User;
    private readonly StepWiseDbContext _db = db;


    public async Task Schedule(int orgId, string kind, string key) {
        _db.Jobs.Add(new Job {
            OrgId = orgId,
            Kind = kind,
            Key = key
        });
        await _db.SaveChangesAsync();
    }

    public async Task<List<Job>> Checkout(int orgId, int limit = 1) {
        // var authResult = await _auth.AuthorizeAsync(User, new OrgKey(orgId), JobOperations.Read);
        var nextVisibleAt = DateTime.UtcNow.AddSeconds(30);

        await using var tx = await _db.Database.UseExistingOrNewTransaction();

        var jobs = await _db.Jobs
            .Where(j => 
                j.OrgId == orgId && j.VisibleAt <= DateTime.UtcNow)
            .TagWith(UpdateTags.ForUpdateSkipLocked)
            .Take(limit)
            .ToListAsync();
        jobs.ForEach(j => { j.Reservation = Guid.NewGuid(); j.VisibleAt = nextVisibleAt; });

        await _db.SaveChangesAsync();
        await (tx?.CommitAsync() ?? Task.CompletedTask);

        return jobs;
    }

    public async Task Delete(int orgId, string key) {
        var authResult = await _auth.AuthorizeAsync(User, new OrgKey(orgId), JobOperations.Delete);

        await _db.Jobs.Where(j => j.OrgId == orgId && j.Key == key).ExecuteDeleteAsync();
    }

    public async Task ChangeVisibility(int orgId, Guid jobId) {
        var authResult = await _auth.AuthorizeAsync(User, new OrgKey(orgId), JobOperations.Update);
        var nextVisibleAt = DateTime.UtcNow.AddSeconds(30);

        await using var tx = await _db.Database.UseExistingOrNewTransaction();

        var job = await _db.Jobs
            .Where(j => j.OrgId == orgId && j.Id == jobId)
            .TagWith(UpdateTags.ForUpdateSkipLocked)
            .SingleAsync();
        
        job.VisibleAt = nextVisibleAt;
        await _db.SaveChangesAsync();
        await (tx?.CommitAsync() ?? Task.CompletedTask);
    }
}