using Microsoft.AspNetCore.Authorization;
using StepWise.Authorization;
using StepWise.Services;
using Microsoft.EntityFrameworkCore;
using StepWise.Data.Models;
using StepWise.Server;

namespace StepWise.Organizations;

public static class OrganizationsFeature {
    public static IServiceCollection AddStepWiseOrganizations(this IServiceCollection services) {
        services.AddScoped<OrganizationService>();
        services.AddSingleton<IAuthorizationHandler, OrgAuthorizationHandler>();
        services.AddScoped<IOrgAccessor>(x => x.GetRequiredService<OrgAccessor>());
        services.AddScoped<OrgAccessor>();
        return services;
    }

    public static IApplicationBuilder UseOrganizationContext(this IApplicationBuilder app) {
        app.Use(async (context, next) => {
            var org = context.RequestServices.GetRequiredService<OrgAccessor>();

            var orgIdStr = context.Request.Headers["x-sw-org-id"].ToString();
            if (!int.TryParse(orgIdStr, out var orgId)) orgId = -1;

            org.Id = orgId;

            await next.Invoke();
        });
        return app;
    }

    public static ModelBuilder ConfigureOrganizations(this ModelBuilder builder) {
        builder.Entity<ApplicationUser>()
            .HasMany(u => u.Orgs)
            .WithMany()
            .UsingEntity<UserOrgMembership>();
        return builder;
    }
}
