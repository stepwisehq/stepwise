using Microsoft.EntityFrameworkCore;
using Npgsql;
using OpenIddict.Abstractions;
using OpenIddict.Core;
using StepWise.Data.Models;
using StepWise.Dto;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace StepWise.ConnectedApps;

public partial class ConnectionGrants(
    StepWiseDbContext db,
    OpenIddictAuthorizationManager<ConnectionGrant> authorizations,
    OpenIddictTokenManager<ConnectedToken> tokens,
    IServiceScopeFactory scopeFactory,
    ILogger<ConnectionGrants> logger) {
    public async Task<Guid> ApproveAsync(Guid applicationId, Guid userId, int orgId, CancellationToken ct) {
        while (true) {
            await using var scope = scopeFactory.CreateAsyncScope();
            var manager = scope.ServiceProvider.GetRequiredService<OpenIddictAuthorizationManager<ConnectionGrant>>();
            await foreach (var grant in manager.FindAsync(userId.ToString(), applicationId.ToString(),
                Statuses.Valid, AuthorizationTypes.Permanent, scopes: null, cancellationToken: ct)) {
                if (grant.OrgId == orgId)
                    return grant.Id;
            }

            var connection = new ConnectionGrant { OrgId = orgId };
            await manager.PopulateAsync(connection, new OpenIddictAuthorizationDescriptor {
                ApplicationId = applicationId.ToString(),
                CreationDate = DateTimeOffset.UtcNow,
                Subject = userId.ToString(),
                Status = Statuses.Valid,
                Type = AuthorizationTypes.Permanent
            }, ct);

            try {
                await manager.CreateAsync(connection, ct);
                return connection.Id;
            }
            catch (DbUpdateException exception) when (exception.InnerException is PostgresException {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: ConnectionGrant.ActiveIndex
            }) {
                // The losing insert must not share a tracked context with the winner lookup.
            }
        }
    }

    public async Task<bool> IsValidAsync(Guid grantId, Guid userId, int orgId, string clientId, CancellationToken ct) {
        return await db.Set<ConnectionGrant>().AsNoTracking().AnyAsync(grant =>
            grant.Id == grantId && grant.Subject == userId.ToString() && grant.OrgId == orgId &&
            grant.Type == AuthorizationTypes.Permanent && grant.Status == Statuses.Valid &&
            grant.Application != null && grant.Application.ClientId == clientId, ct);
    }

    public async Task<List<ConnectedAppDto>> ListAsync(Guid userId, CancellationToken ct) {
        return await (from grant in db.Set<ConnectionGrant>().AsNoTracking()
                      join org in db.Orgs on grant.OrgId equals (int?)org.Id
                      where grant.Subject == userId.ToString() && grant.Type == AuthorizationTypes.Permanent &&
                          grant.Status == Statuses.Valid && grant.Application != null
                      orderby grant.Application!.DisplayName, org.Name
                      select new ConnectedAppDto {
                          Id = grant.Id,
                          AppName = grant.Application!.DisplayName ?? grant.Application.ClientId ?? "Connected app",
                          OrgName = org.Name,
                      })
            .ToListAsync(ct);
    }

    public async Task<bool> DisconnectAsync(Guid grantId, Guid userId, CancellationToken ct) {
        var grant = await authorizations.FindByIdAsync(grantId.ToString(), ct);
        if (grant is null || grant.Subject != userId.ToString() ||
            grant.Type != AuthorizationTypes.Permanent || grant.OrgId is null)
            return false;

        if (grant.Status != Statuses.Revoked && !await authorizations.TryRevokeAsync(grant, ct)) {
            // TryRevoke mutates the tracked entity even when the write loses a concurrency race.
            await using var scope = scopeFactory.CreateAsyncScope();
            var committed = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
            if (!await committed.Set<ConnectionGrant>().AnyAsync(g => g.Id == grantId && g.Status == Statuses.Revoked, ct))
                return false;
        }

        try {
            await tokens.RevokeByAuthorizationIdAsync(grantId.ToString(), ct);
        }
        catch (Exception exception) when (exception is not OperationCanceledException) {
            LogTokenCleanupFailure(logger, exception, grantId);
        }

        return true;
    }

    [LoggerMessage(Level = LogLevel.Warning,
        Message = "Connection {GrantId} is revoked but token cleanup failed; disconnect can be retried")]
    private static partial void LogTokenCleanupFailure(ILogger logger, Exception exception, Guid grantId);
}
