using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StepWise.Data.Models;
using StepWise.Services;

namespace StepWise.Server.Tests;

public record AuthorizationTestUser(Guid Id, string Email, int[] OrganizationIds);

public record AuthorizationTestContext(
    int OrganizationAId,
    int OrganizationBId,
    AuthorizationTestUser OrganizationAUser,
    AuthorizationTestUser OrganizationBUser,
    AuthorizationTestUser BothOrganizationsUser,
    AuthorizationTestUser NoOrganizationsUser)
{
    public HttpClient CreateClient(CustomWebApplicationFactory<Program> factory, AuthorizationTestUser user)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(AuthorizationTestAuthenticationHandler.UserIdHeader, user.Id.ToString());
        client.DefaultRequestHeaders.Add(AuthorizationTestAuthenticationHandler.EmailHeader, user.Email);
        foreach (var organizationId in user.OrganizationIds)
        {
            client.DefaultRequestHeaders.Add(
                AuthorizationTestAuthenticationHandler.OrganizationIdHeader,
                organizationId.ToString());
        }
        return client;
    }

    public AuthorizationTestUser GetUser(string propertyName) => propertyName switch
    {
        nameof(OrganizationAUser) => OrganizationAUser,
        nameof(OrganizationBUser) => OrganizationBUser,
        nameof(BothOrganizationsUser) => BothOrganizationsUser,
        nameof(NoOrganizationsUser) => NoOrganizationsUser,
        _ => throw new ArgumentOutOfRangeException(nameof(propertyName)),
    };

    public static async Task<AuthorizationTestContext> CreateAsync(CustomWebApplicationFactory<Program> factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var organizations = scope.ServiceProvider.GetRequiredService<OrganizationService>();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var suffix = Guid.NewGuid().ToString("N");
        var organizationA = await organizations.CreateOrg(new()
        {
            Name = $"Authorization A {suffix}",
            Key = $"authorization-a-{suffix}",
        });
        var organizationB = await organizations.CreateOrg(new()
        {
            Name = $"Authorization B {suffix}",
            Key = $"authorization-b-{suffix}",
        });

        AuthorizationTestUser CreateUser(string name, params int[] organizationIds) =>
            new(Guid.NewGuid(), $"authorization-{name}-{suffix}@example.com", organizationIds);

        var organizationAUser = CreateUser("a", organizationA.Id);
        var organizationBUser = CreateUser("b", organizationB.Id);
        var bothOrganizationsUser = CreateUser("both", organizationA.Id, organizationB.Id);
        var noOrganizationsUser = CreateUser("none");
        var users = new[]
        {
            organizationAUser,
            organizationBUser,
            bothOrganizationsUser,
            noOrganizationsUser,
        };
        db.Users.AddRange(users.Select(user => new ApplicationUser
        {
            Id = user.Id,
            UserName = user.Email,
            NormalizedUserName = user.Email.ToUpperInvariant(),
            Email = user.Email,
            NormalizedEmail = user.Email.ToUpperInvariant(),
            EmailConfirmed = true,
            OrgId = null,
        }));
        await db.SaveChangesAsync();

        Assert.False(await db.UserOrgMemberships.AnyAsync(membership => users.Select(user => user.Id).Contains(membership.UserId)));

        return new(
            organizationA.Id,
            organizationB.Id,
            organizationAUser,
            organizationBUser,
            bothOrganizationsUser,
            noOrganizationsUser);
    }
}
