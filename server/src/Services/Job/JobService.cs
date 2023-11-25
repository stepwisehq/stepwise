using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using StepWise.Authorization;
using StepWise.Data.Extensions;
using StepWise.Data.Interceptors;
using StepWise.Data.Models;
using StepWise.Server;

namespace StepWise.Services;

public class JobService(IUserAccesor user, IAuthorizationService auth, DocService docs, StepWiseDbContext db, OrchestrationService orch) {
    private readonly IAuthorizationService _auth = auth;
    private ClaimsPrincipal User => user.User;
    private readonly DocService _docs = docs;
    private readonly OrchestrationService _orch = orch;
    private readonly StepWiseDbContext _db = db;


    public async Task Schedule(int orgId, string kind, string key) {
        _db.Jobs.Add(new Job {
            OrgId = orgId,
            Kind = kind,
            Key = key
        });
        await _db.SaveChangesAsync();
    }

    public async Task<List<Job>> Checkout(int orgId, Guid reservation, int limit = 1) {
        var authResult = await _auth.AuthorizeAsync(User, new OrgKey(orgId), JobOperations.Read);
        var nextVisibleAt = DateTime.UtcNow.AddSeconds(30);

        await using var tx = await _db.Database.UseExistingOrNewTransaction();

        var jobs = await _db.Jobs
            .Where(j => 
                j.OrgId == orgId && j.VisibleAt >= DateTime.UtcNow)
            .TagWith(UpdateTags.ForUpdateSkipLocked)
            .Take(limit)
            .ToListAsync();
        jobs.ForEach(j => { j.Reservation = reservation; j.VisibleAt = nextVisibleAt; });

        await _db.SaveChangesAsync();
        await (tx?.CommitAsync() ?? Task.CompletedTask);

        return jobs;
    }

    public async Task Delete(int orgId, string key, Guid reservation) {
        var authResult = await _auth.AuthorizeAsync(User, new OrgKey(orgId), JobOperations.Delete);
        var nextVisibleAt = DateTime.UtcNow.AddMinutes(10);

        await _db.Jobs.Where(j => j.OrgId == orgId && j.Key == key && j.Reservation == reservation).ExecuteDeleteAsync();
    }

    public async Task ChangeVisibility(int orgId, Guid jobId) {
        var authResult = await _auth.AuthorizeAsync(User, new OrgKey(orgId), JobOperations.Update);
        var nextVisibleAt = DateTime.UtcNow.AddSeconds(30);

        await using var tx = await _db.Database.UseExistingOrNewTransaction();

        var job = await _db.Jobs
            .Where(j => j.OrgId == orgId && j.Id == jobId)
            .TagWith(UpdateTags.ForUpdateSkipLocked)
            .SingleAsync();
        
        job.VisibleAt = DateTime.UtcNow.AddMinutes(10);
        await _db.SaveChangesAsync();
        await (tx?.CommitAsync() ?? Task.CompletedTask);
    }
}