using Microsoft.EntityFrameworkCore;
using StepWise.Data.Extensions;
using StepWise.Data.Models;
using StepWise.Pages;
using StepWise.Dto;

namespace StepWise.Services;

public class OrganizationService(StepWiseDbContext db, DocumentationProvisioner documentation) {
    public async Task<int?> GetSoleMembershipOrgIdAsync(Guid userId, CancellationToken cancellationToken = default) {
        var organizationIds = await db.UserOrgMemberships
            .Where(membership => membership.UserId == userId)
            .Select(membership => membership.OrgId)
            .Take(2)
            .ToListAsync(cancellationToken);

        return organizationIds.Count == 1 ? organizationIds[0] : null;
    }

    public Task<bool> HasMembershipAsync(Guid userId, int orgId, CancellationToken ct) =>
        db.UserOrgMemberships.AnyAsync(m => m.UserId == userId && m.OrgId == orgId, ct);

    public Task<string> GetNameAsync(int orgId, CancellationToken ct) =>
        db.Orgs.Where(org => org.Id == orgId).Select(org => org.Name).SingleAsync(ct);

    public async Task<Organization> CreateOrg(OrgCreateDto dto) {
        await using var transaction = await db.Database.UseExistingOrNewTransaction();
        var org = new Organization {
            Name = dto.Name,
            Key = dto.Key,
            EmailDomain = dto.EmailDomain,
        };

        db.Workspaces.Add(CreateDefaultWorkspaceEntity(org));
        db.Orgs.Add(org);
        await db.SaveChangesAsync();
        if (org.Id == await db.Orgs.MinAsync(existing => existing.Id))
            await documentation.ProvisionAsync();
        await (transaction?.CommitAsync() ?? Task.CompletedTask);
        return org;
    }

    public async Task<Workspace> CreateDefaultWorkspace(Organization org) {
        var workspace = CreateDefaultWorkspaceEntity(org);
        db.Workspaces.Add(workspace);
        await db.SaveChangesAsync();
        return workspace;
    }

    private static Workspace CreateDefaultWorkspaceEntity(Organization org) {
        return new Workspace {
            Name = "Default",
            Key = "default",
            Org = org,
            IsDefault = true,
            PageContainer = new()
        };
    }
}
