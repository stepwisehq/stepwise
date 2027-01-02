using OpenIddict.EntityFrameworkCore.Models;

namespace StepWise.ConnectedApps;

public class ConnectedApplication : OpenIddictEntityFrameworkCoreApplication<Guid, ConnectionGrant, ConnectedToken>;
public class ConnectedToken : OpenIddictEntityFrameworkCoreToken<Guid, ConnectedApplication, ConnectionGrant>;

public class ConnectionGrant : OpenIddictEntityFrameworkCoreAuthorization<Guid, ConnectedApplication, ConnectedToken> {
    public const string ActiveIndex = "ux_active_connection";
    public int? OrgId { get; set; }
}
