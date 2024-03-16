using Microsoft.EntityFrameworkCore;
using StepWise.Data.Models;

namespace StepWise.Secrets;

public class SecretService(StepWiseDbContext db) {
    private StepWiseDbContext _db = db;

    public async Task<List<Secret>> List(int orgId, int? workspaceId) {
        var secrets = await _db.Secrets.Where(s => s.OrgId == orgId && s.WorkspaceId == workspaceId).ToListAsync();
        return secrets;
    }

    public async Task<Secret> Create(int orgId, int? workspaceId, string name, string value) {
        var secret = new Secret {
            OrgId = orgId,
            Name = name,
            Value = value
        };

        await _db.Secrets.AddAsync(secret);
        await _db.SaveChangesAsync();
        return secret;
    }

    public async Task Delete(int orgId, int? workspaceId, string name) {
        await _db.Secrets.Where(s => s.OrgId == orgId && s.WorkspaceId == workspaceId && s.Name == name).ExecuteDeleteAsync();
    }
}