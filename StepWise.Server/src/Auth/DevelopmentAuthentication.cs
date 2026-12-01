using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.Services;

namespace StepWise.Auth;

public record DevelopmentUserPersona(Guid Id, string DisplayName, string UserName, bool IsSysAdmin);

public static class DevelopmentAuthentication
{
    public const string OrganizationKey = "development";

    public static DevelopmentUserPersona[] Users { get; } =
    [
        new(new("0f759f3d-c66f-4f2d-8386-a2654527cc29"), "Developer", "developer@stepwise.test", false),
        new(new("654c1ef1-c5a2-4853-84c2-97ca24524296"), "Collaborator", "collaborator@stepwise.test", false),
        new(new("21ef05a2-c34d-4d6b-89d0-29cf4ae52991"), "Administrator", "admin@stepwise.test", true),
    ];

    public static bool IsAvailable(IHostEnvironment environment)
    {
#if DEBUG
        return environment.IsDevelopment();
#else
        return false;
#endif
    }

    public static bool IsAllowedUser(Guid userId) => Users.Any(user => user.Id == userId);

    public static bool IsSameOrigin(HttpRequest request)
    {
        if (!Uri.TryCreate(request.Headers.Origin.ToString(), UriKind.Absolute, out var origin))
        {
            return false;
        }

        var requestOrigin = $"{request.Scheme}://{request.Host}";
        return string.Equals(origin.GetLeftPart(UriPartial.Authority), requestOrigin, StringComparison.OrdinalIgnoreCase);
    }
}

public static class DevelopmentUserInitialization
{
    public static async Task InitializeDevelopmentUsersAsync(this WebApplication app)
    {
        if (!DevelopmentAuthentication.IsAvailable(app.Environment))
        {
            return;
        }

        await using var scope = app.Services.CreateAsyncScope();

        try
        {
            await scope.ServiceProvider.GetRequiredService<DevelopmentUserProvisioner>().ProvisionAsync();
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException("Development user provisioning failed.", exception);
        }
    }
}

public class DevelopmentUserProvisioner(
    StepWiseDbContext db,
    OrganizationService organizations,
    UserManager<ApplicationUser> users)
{
    public async Task ProvisionAsync()
    {
        await using var transaction = await db.Database.BeginTransactionAsync();

        var organization = await db.Orgs.SingleOrDefaultAsync(org => org.Key == DevelopmentAuthentication.OrganizationKey)
            ?? await organizations.CreateOrg(new()
            {
                Key = DevelopmentAuthentication.OrganizationKey,
                Name = "Development",
            });

        if (!await db.Workspaces.AnyAsync(workspace => workspace.OrgId == organization.Id && workspace.IsDefault))
        {
            await organizations.CreateDefaultWorkspace(organization);
        }

        foreach (var persona in DevelopmentAuthentication.Users)
        {
            await EnsureUserAsync(persona, organization);
        }

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private async Task EnsureUserAsync(DevelopmentUserPersona persona, Organization organization)
    {
        var user = await users.FindByIdAsync(persona.Id.ToString());
        if (user is null)
        {
            var conflictingUser = await users.FindByNameAsync(persona.UserName);
            if (conflictingUser is not null)
            {
                throw new InvalidOperationException(
                    $"Cannot provision development persona '{persona.DisplayName}' because username '{persona.UserName}' belongs to another user.");
            }

            user = new()
            {
                Id = persona.Id,
                UserName = persona.UserName,
                Email = persona.UserName,
                EmailConfirmed = true,
                OrgId = organization.Id,
                IsSysAdmin = persona.IsSysAdmin,
            };
            user.OrgMemberships.Add(new()
            {
                OrgId = organization.Id,
                IsPrimary = true,
            });

            var result = await users.CreateAsync(user);
            if (!result.Succeeded)
            {
                var errors = string.Join("; ", result.Errors.Select(error => $"{error.Code}: {error.Description}"));
                throw new InvalidOperationException(
                    $"Could not create development persona '{persona.DisplayName}' ({persona.UserName}): {errors}");
            }

            return;
        }

        if (!await db.UserOrgMemberships.AnyAsync(membership =>
                membership.UserId == user.Id && membership.OrgId == organization.Id))
        {
            db.UserOrgMemberships.Add(new()
            {
                UserId = user.Id,
                OrgId = organization.Id,
                IsPrimary = user.OrgId == organization.Id,
            });
        }
    }
}
