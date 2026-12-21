# Connected apps

This is a controlled OAuth issuance and disconnect pilot. **Keep MCP disabled.**
The server refuses to start with both features enabled. No StepWise resource
accepts these access tokens yet. Do not use this to expose fixed-account MCP.

With the shared database migrated, set `ConnectedApps:Enabled=true` and
`ConnectedApps:Issuer=https://stepwise.example/` (the public HTTPS root, not
`UiBaseUrl`). Serve the SPA and forward `/api`, `/connect` and `/.well-known`
on that origin. Preserve Host and HTTPS or have a trusted proxy overwrite
forwarded headers; do not trust client-supplied forwarding headers. Redact
query strings, redirect locations and request/response bodies in proxy and
application logs. Keep OpenIddict and ASP.NET request logging at Warning or higher.

For a local Development run, set the issuer to the actual HTTPS UI origin;
Vite proxies the server routes. Loopback Development and Test use local
development certificates. Otherwise supply `ConnectedApps:SigningThumbprints`
and `ConnectedApps:EncryptionThumbprints` as nonempty arrays referencing
distinct certificates with private keys in the server's personal certificate
store. Install the same keys on each replica. When rotating, include the
previous keys until all outstanding credentials have expired. Share the
existing Data Protection key ring for cookies and consent forms too.

Discovery: `/.well-known/oauth-authorization-server`. The seeded public native
client is `stepwise-codex`, with callback `http://127.0.0.1/callback` (variable
port). Use code + S256, no scope, and the exact issuer-relative `/mcp` resource
on both authorization and token requests. Approval always requires an eligible
signed-in user with exactly one membership. Access lasts up to 15 minutes,
without refresh. Signing out does not disconnect. Visit `/connect/apps` to
disconnect all devices for a connection, even after losing membership.

By default ordinary StepWise sign-in suffices. For an organization requiring
SSO, set `Auth:OrganizationPolicy` with its integer `OrgId`, a unique string
`Revision`, and `RequiresSso=true`: **delegation is denied** until organization
SSO exists. This does not enforce SSO on ordinary web or API access. An optional
`AccessUntil` is an absolute UTC deadline for that policy. Change the revision
for every policy change, including rollback; never reuse a previous revision
or remove the policy to revert to the default.
