# MCP pages

StepWise exposes `search_pages` and `get_page` at `/mcp` using the official C# MCP
SDK and stateless Streamable HTTP. Both tools use authorized page operations for
ordinary pages and workflow-associated runbooks.

Feature tools live with their owner: [page tools and their tests](../Pages/Mcp/).
This directory owns shared transport, configuration, and request context.
[Program](../Program.cs) explicitly registers the feature tools with the SDK builder.

The SDK's stateless transport uses `HttpContext.RequestServices` and disables
additional message scopes. Context middleware and tool services therefore share
the same scoped user and organization accessors. Keep this behavior when updating
the SDK or transport.

## Server setup

MCP is off by default (`/mcp` returns 404). Follow the [Connected Apps
setup](../ConnectedApps/README.md) for certificates, proxy trust and logging,
then configure the server and restart it:

```text
SW_ConnectedApps__Enabled=true
SW_ConnectedApps__Issuer=https://stepwise.example/
SW_Mcp__Enabled=true
```

Use one public HTTPS origin for the UI, authorization server and resource.
Forward `/mcp`, including the Authorization header, and `/.well-known/`.
A POST without credentials returns 401 with a Bearer challenge pointing to
`/.well-known/oauth-protected-resource/mcp`. If supplied, Origin must match
the configured issuer origin. Do not log authorization headers or login URLs.

Every MCP request requires an access token for this resource and a valid
connection. The current user must still be eligible and belong to the bound
organization (otherwise 403). Permissions are loaded afresh, restricted to
that organization. Neither cookies nor `x-sw-org-id` can switch it. Removing
membership blocks use but does not disconnect the app; restoring membership
can restore access until expiry. To roll back, disable MCP, not authentication.
Starting MCP without Connected Apps is an error. Remove any old fixed-account
settings; they no longer select an identity.

Browser links default to the request's scheme, host, and base path. If the UI is
hosted separately, set the optional application-wide `UiBaseUrl`, for example
`SW_UiBaseUrl=https://your-stepwise-ui.example`. This shared setting is independent
of MCP and Pages. It must be an absolute HTTP(S) URL without a query or fragment
and may include a base path.

When running through Aspire, the AppHost supplies `SW_UiBaseUrl` from the UI's
allocated endpoint automatically, including its scheme and randomized port.
No manual UI URL configuration is needed for that workflow.

[PagesFeature](../Pages/PagesFeature.cs) registers the named `PageView` SPA
fallback route. [PageService.GetUrl](../Pages/PageService.cs) returns a `Uri`
using the existing [HTTP link generator](../Api/HttpLinkGenerator.cs), which
resolves the origin internally. Callers supply the organization, workspace, and page IDs. Each tool
serializes the generated URI without changing it.

## Codex setup

For Codex CLI 0.162.1, use the seeded public client in the CLI's
[configuration](https://developers.openai.com/codex/mcp):

```toml
[mcp_servers.stepwise]
url = "https://stepwise.example/mcp"

[mcp_servers.stepwise.oauth]
client_id = "stepwise-codex"
callback_url = "http://127.0.0.1/callback"
```

Run `codex mcp login stepwise`, sign in and approve. The browser and CLI
must trust the HTTPS origin, and the browser must reach the CLI's temporary
loopback port. The CLI supplies the resource automatically; do not add
`oauth_resource` or a secret. Approval requires exactly one current
membership. The organization is shown, not selected.

With scopes omitted, approval is access-only: repeat interactive login when the
15-minute access token expires. For automatic renewal, add this line directly
below `url`, under `[mcp_servers.stepwise]`, not its `oauth` subsection:

```toml
scopes = ["offline_access"]
```

Run `codex mcp login stepwise` again and explicitly approve ongoing renewal.
Changing configuration alone does not upgrade existing credentials. The issuer
intentionally omits optional `offline_access` from discovery so Codex CLI 0.162.1
does not automatically request it for access-only configurations.

A successful refresh rotates the token and gives that device another 30 days to
renew. Tool calls, CLI restarts and another device's activity do not extend its
window. After 30 days without successful renewal, log in and approve again.
Clients must serialize renewal and persist the replacement token. Strict replay
detection means retrying an already-used refresh token, including after a lost
response, revokes the shared connection and sibling devices; fresh interactive
login is then required. See [Connected Apps](../ConnectedApps/README.md) for
rotation, cleanup and key retention.

To revoke access and renewal for all devices on that connection, use **Disconnect
all devices** in **Settings → Connected apps** or visit `/connect/apps` directly.
Signing out of the browser or clearing local
CLI credentials does not revoke the grant. The optional Aspire Inspector is not
a registered OAuth client.

For [isolated Aspire development](../../../README.md#run-the-distributed-app),
wait for the server and UI, then use the allocated HTTPS **UI** origin
(including port) for both the issuer and the CLI URL. Vite proxies MCP and
OAuth. Set the server's startup settings in its ignored `appsettings.Local.json`
(without the `SW_` prefix), restart the server resource and use a development
persona. Update the origin when Aspire allocates new ports.
For faster local expiry and renewal checks, use the optional
[Development lifetime overrides](../ConnectedApps/README.md#short-development-lifetimes)
(`00:02:00` access / `00:10:00` refresh), restart the server and log in again.
Production defaults stay unchanged; the consent form shows effective lifetimes.

## Tool contract

`search_pages` requires a string `query`, trims surrounding whitespace, and rejects
blank search text with a tool error. It returns structured content:

```json
{
  "results": [
    {
      "id": "01900000-0000-7000-8000-000000000001",
      "name": "Recovery guide",
      "excerpt": "Restart the service after checking its health.",
      "url": "https://your-stepwise-ui.example/1/2/01900000-0000-7000-8000-000000000001",
      "isRunbook": false
    }
  ]
}
```

The existing search owns ranking, the ten-result limit, title indexing on rename, published
body indexing, optional semantics, and keyword fallback. Excerpts decode HTML
entities, remove only the search-generated `<b>` highlights, normalize whitespace, and cap text at 300
characters. No matches return a successful `{"results":[]}`. The SDK owns protocol
validation and sanitized unexpected tool errors; cancellation reaches page search.

`get_page` requires a UUID `pageId`, normally taken from a search result. It returns
the current publication's exact document revision as Markdown:

```json
{
  "id": "01900000-0000-7000-8000-000000000001",
  "name": "Recovery guide",
  "url": "https://your-stepwise-ui.example/1/2/01900000-0000-7000-8000-000000000001",
  "isRunbook": false,
  "content": "# Recovery\n\nRestart the service after checking its health.\n",
  "publication": {
    "id": "01900000-0000-7000-8000-000000000002",
    "doc": { "id": "01900000-0000-7000-8000-000000000003", "version": 4 },
    "publishedAt": "2026-10-06T12:00:00Z"
  }
}
```

The title reflects current page metadata. `publication` uses the existing
[PagePublicationDto](../Pages/PageDto.cs) shape: the publication ID and timestamp,
document ID/version, and optional `workflowRef` with workflow ID and revision.
Draft edits do not affect content until the page is republished. There is no
historical-version selection or draft fallback. Unpublished pages return
`Page has not been published.`; missing pages return `Page not found.`. Access
failures return a permission error without page content or metadata.

Runbooks retain their prose and ordering. Workflow nodes become paragraphs such as
`Workflow step: Restart service; restart; <step ID> (execution details omitted).`,
followed by their child prose. Available names and identifiers are included; task
configuration and execution details are omitted. The shared Markdown serializer
still owns formatting, HTML fallbacks, and image behavior. Asset URLs are not
fetched or resolved by the tool, and content is not silently truncated.

To verify a client connection, discover tools by name, search for known ordinary
pages and runbooks, pass a returned `id` to `get_page`, and inspect its content and
publication revision. Open the returned `url` in a browser signed into StepWise.
MCP authentication does not sign the browser in. Title-only search matches may
include unpublished pages; `get_page` clearly reports that they are unpublished.
