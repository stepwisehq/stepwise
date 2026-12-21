using Microsoft.EntityFrameworkCore;
using OpenIddict.EntityFrameworkCore.Models;
using StepWise.Data.Models;

namespace StepWise.ConnectedApps;

public class ConnectedApplication : OpenIddictEntityFrameworkCoreApplication<Guid, ConnectionGrant, ConnectedToken>;
public class ConnectedToken : OpenIddictEntityFrameworkCoreToken<Guid, ConnectedApplication, ConnectionGrant>;

public class ConnectionGrant : OpenIddictEntityFrameworkCoreAuthorization<Guid, ConnectedApplication, ConnectedToken> {
    public const string ActiveIndex = "ux_active_connection";
    public int? OrgId { get; set; }
}

public static class ConnectedAppsFeature {
    public static ModelBuilder ConfigureConnectedApps(this ModelBuilder builder) {
        builder.UseOpenIddict<ConnectedApplication, ConnectionGrant, OpenIddictEntityFrameworkCoreScope<Guid>, ConnectedToken, Guid>();

        var grant = builder.Entity<ConnectionGrant>();
        grant.HasOne<Organization>().WithMany().HasForeignKey(g => g.OrgId).OnDelete(DeleteBehavior.Restrict);
        grant.ToTable(table => table.HasCheckConstraint("ck_permanent_connection",
            "type <> 'permanent' OR (org_id IS NOT NULL AND application_id IS NOT NULL AND subject IS NOT NULL)"));
        grant.HasIndex("ApplicationId", nameof(ConnectionGrant.Subject), nameof(ConnectionGrant.OrgId))
            .IsUnique().HasDatabaseName(ConnectionGrant.ActiveIndex)
            .HasFilter("type = 'permanent' AND status = 'valid'");
        return builder;
    }
}
