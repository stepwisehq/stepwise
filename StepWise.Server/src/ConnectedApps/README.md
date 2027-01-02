# Connected apps

Connected Apps can run alone for controlled OAuth testing. To accept access
tokens, also enable [MCP](../Mcp/README.md). The ordinary APIs do not accept
these credentials. Both features default to off.

With the shared database migrated, set `ConnectedApps:Enabled=true` and
`ConnectedApps:Issuer=https://stepwise.example/` (the public HTTPS root, not
`UiBaseUrl`). Serve the SPA and forward `/api`, `/connect`, `/mcp` and `/.well-known`
on that origin. Preserve Host and HTTPS or have a trusted proxy overwrite
forwarded headers; do not trust client-supplied forwarding headers. Redact
query strings, redirect locations and request/response bodies in proxy and
application logs. Keep OpenIddict and ASP.NET request logging at Warning or higher.

The browser loads React at `/auth/consent` and `/settings/connected-apps`. If a
separate web server serves the SPA, route those paths to the same index document
as the workspace. Send `Content-Security-Policy: frame-ancestors 'none'; base-uri 'none'`,
`Referrer-Policy: no-referrer` and `Cache-Control: no-store` on SPA documents,
including workspace pages that host Settings. Keep all `/connect/` requests on
the server. The approval form submits directly to `/connect/authorize` so the
browser follows the OAuth callback.

The generated browser client reads the list and consent details from
`/api/v1/connected-apps` and `/api/v1/connected-apps/consent`. The latter
only reads a cached request validated by OpenIddict. To disconnect, send the
list's `requestToken` in the `RequestVerificationToken` header on
`DELETE /api/v1/connected-apps/{grantId}`. These endpoints require the issuer
origin and a browser session, ignore the ambient organization, and return
404 when the feature is disabled. Their OpenAPI contract remains available
for client generation regardless of the feature flag.

For a local Development run, set the issuer to the actual HTTPS UI origin;
Vite proxies the server routes. Loopback Development and Test use local
development certificates. Otherwise supply `ConnectedApps:SigningThumbprints`
and `ConnectedApps:EncryptionThumbprints` as nonempty arrays referencing
distinct certificates with private keys in the server's personal certificate
store. Install the same keys on each replica. When rotating, include the
previous keys until all outstanding credentials have expired, including refresh
tokens with up to 30 days remaining. Share the
existing Data Protection key ring for cookies and consent forms too.

Discovery: `/.well-known/oauth-authorization-server`. The seeded public native
client is `stepwise-codex`, with callback `http://127.0.0.1/callback` (variable
port). Use code + S256 and the exact issuer-relative `/mcp` resource on both
authorization and token requests, including refresh. Approval always requires an
eligible signed-in user with exactly one membership. Access lasts up to 15 minutes.
A scope-free approval stays access-only; explicitly requesting and approving
`offline_access` also grants refresh tokens. Existing credentials are never
upgraded; request the scope in a fresh interactive login. Discovery intentionally
omits this optional scope from `scopes_supported` (permitted by RFC 8414), because
Codex CLI 0.162.1 automatically requests advertised scopes.

By default, each refresh token expires 30 days after issuance. A successful refresh replaces
it and starts another 30-day window, with no absolute connection deadline. MCP
calls, failed refreshes, CLI restarts and another device's renewals do not extend
that token's lifetime. After inactivity expiry, approve again interactively.
Refresh needs no browser session or redirect URI and cannot expand the approved
scope.

Rotation uses strict replay detection with no reuse grace period. Reusing a
redeemed refresh token before its original expiry revokes the shared connection,
including sibling devices, but not other connections. Clients must serialize
refresh and save the replacement token: a lost response followed by retrying the
old token can disconnect every device. Recover with a fresh interactive login;
login does not revive expired or revoked credentials.

Signing out does not disconnect. Use **Account menu → Settings → Connected apps**
or visit `/connect/apps` to disconnect all devices for an app and organization.
Disconnect blocks both existing access and renewal on subsequent requests; it
does not interrupt in-flight calls.

Password and Google login both use the same StepWise Identity session.
Approval, code exchange, refresh and each MCP request check current account eligibility
and membership.
Only enable connected apps where ordinary StepWise sign-in is sufficient.
Requiring organization-specific SSO is not supported.

Cleanup runs at startup and daily while Connected Apps is enabled, using the
stock OpenIddict token manager followed by the authorization manager in a fresh
scope. It preserves active credentials, valid permanent connections and redeemed
refresh tokens through their original lifetime for replay detection. Failures
produce a warning and retry on the next daily pass; cleanup is not client renewal.

## Short Development lifetimes

For faster local expiry checks, set optional `ConnectedApps:AccessTokenLifetime`
and `ConnectedApps:RefreshTokenLifetime` in the server's ignored
`appsettings.Local.json`, using TimeSpan strings:

```json
{
  "ConnectedApps": {
    "AccessTokenLifetime": "00:02:00",
    "RefreshTokenLifetime": "00:10:00"
  }
}
```

Restart the server and log in again to issue credentials with these lifetimes;
existing credentials retain their expiry. Overrides are Development-only and
must be positive whole seconds, at most 15 minutes for access and 30 days for
refresh. Normal
production defaults remain 15 minutes and 30 days. Consent shows the effective
lifetimes. Cleanup keeps its 30-day retention window even with shorter settings,
to preserve previously issued credentials and replay evidence across changes.
