using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StepWise.Data.Models;
using StepWise.Services;

namespace StepWise.Server.Tests;

[Collection(ServerIntegrationCollection.Name)]
public class OrganizationMembershipTests(ServerIntegrationFixture fixture)
{
    [Fact]
    public async Task GetSoleMembershipOrgIdAsync_MembershipChanges_UsesOnlySoleLiveMembership()
    {
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var organizations = scope.ServiceProvider.GetRequiredService<OrganizationService>();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var context = fixture.Authorization;
        var user = await db.Users.SingleAsync(user => user.Id == context.NoOrganizationsUser.Id);
        user.OrgId = context.OrganizationAId;
        db.UserOrgMemberships.Add(new() { UserId = context.OrganizationAUser.Id, OrgId = context.OrganizationAId, IsPrimary = true });
        await db.SaveChangesAsync();

        Assert.Null(await organizations.GetSoleMembershipOrgIdAsync(user.Id));

        db.UserOrgMemberships.Add(new() { UserId = user.Id, OrgId = context.OrganizationBId, IsPrimary = false });
        await db.SaveChangesAsync();

        Assert.Equal(context.OrganizationBId, await organizations.GetSoleMembershipOrgIdAsync(user.Id));

        db.UserOrgMemberships.Add(new() { UserId = user.Id, OrgId = context.OrganizationAId, IsPrimary = true });
        await db.SaveChangesAsync();

        Assert.Null(await organizations.GetSoleMembershipOrgIdAsync(user.Id));
    }
}
