using StepWise.Data.Models;
using StepWise.Dto;

namespace StepWise.Services;

public class OrganizationService {
    private readonly StepWiseDbContext _db;

    public OrganizationService(StepWiseDbContext db) {
        _db = db;
    }

    public async Task<Organization> CreateOrg(OrgCreateDto dto) {
        var org = new Organization {
            Name = dto.Name,
            Key = dto.Key,
            EmailDomain = dto.EmailDomain,
        };

        _db.Workspaces.Add(CreateDefaultWorkspaceEntity(org));
        _db.Orgs.Add(org);
        await _db.SaveChangesAsync();
        return org;
    }

    public async Task<Workspace> CreateDefaultWorkspace(Organization org) {
        var workspace = CreateDefaultWorkspaceEntity(org);
        _db.Workspaces.Add(workspace);
        await _db.SaveChangesAsync();
        return workspace;
    }

    private static Workspace CreateDefaultWorkspaceEntity(Organization org) {
        return new Workspace {
            Name = "Default",
            Key = "default",
            Org = org,
            IsDefault = true,
            RunbookContainer = new()
        };
    }
}
