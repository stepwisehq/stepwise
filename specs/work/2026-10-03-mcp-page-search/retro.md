# MCP page search retrospective

- Use Aspire's JavaScript resource integration for Inspector so Node receives the
  development certificate bundle automatically. Proxyless allocated endpoints
  keep Inspector's origin checks aligned with the browser URL, including isolated
  worktrees. Inspector 2.9.0 injects its API token into the served HTML, so the
  ordinary dashboard URL works without custom token generation or log parsing.
- Keep user-facing development runs on normal feature settings. A keyword-only
  MCP smoke test does not validate semantic retrieval. Preserve the isolated
  PostgreSQL database before restarting an app the user has begun editing.

- MCP attributes own protocol/schema exposure; a small tool class supplies the
  fixed organization and converts the existing service DTO into the client contract.
  This keeps search and authorization in their existing owners.
- Feature tools belong under their feature's `Mcp/` directory, with explicit SDK
  registration in Program and shared transport/context in the global MCP area.
- PostgreSQL headlines wrap plain document text in `<b>` highlights. Strip only
  those markers: broad HTML-tag removal also deletes literal comparison conditions.
- Page URL lookup belongs to `PageService`, with the route registered in Pages.
  A named SPA fallback allows the existing HTTP link generator to bind the route
  and handle URL encoding. The shared generator uses the request base by default
  and the optional application-wide UI origin when configured. The page service
  returns a `Uri`; callers need no origin configuration. API action links keep
  using their request origin.
- Request scopes matter: SDK 2.2.0's stateless HTTP transport reuses ASP.NET request
  services and disables extra message scopes. Preserve that behavior when upgrading.
- Real principal creation needs real Identity users and persisted memberships.
  Claims-only authorization fixtures do not validate this boundary. `UserManager`
  also creates the security stamp required by the claims factory.
- Run Aspire-backed integration fixtures and CLI acceptance stacks sequentially
  when they share an AppHost path. The CLI can stop a same-path test AppHost.
- Restore before changing build configurations when package references differ
  between Debug and Release; `--no-restore` can otherwise use incompatible assets.
- Existing creation does not index draft titles. Fixtures must rename or publish
  through existing behavior rather than assume a new page is immediately searchable.
  Consider immediate title indexing on creation as a separate follow-up.
- Two existing semantic integration expectations require below-threshold matches
  despite the configured 0.55 cutoff. Align their fixtures/expectations with the
  search contract separately; this MCP feature preserves the existing cutoff.
- A successful SDK test is distinct from real Codex acceptance. This change verified
  both, and opened the actual Codex-returned UI links separately in Chromium.
  IDE/desktop and cross-machine forwarding remain future acceptance scenarios.
