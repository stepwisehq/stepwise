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

MCP is disabled by default. Configure these startup settings in application
configuration or with the `SW_` environment prefix:

```text
SW_Mcp__Enabled=true
SW_Mcp__UserId=<existing user GUID>
SW_Mcp__OrganizationId=<existing organization integer ID>
```

Choose an existing user with access to the selected organization. The normal
claims factory loads current permissions on every HTTP request. Incoming cookies,
identity headers, and `x-sw-org-id` cannot select a different MCP user or organization.

All callers use this configured account **without MCP authentication**. Enablement
is independent of the environment and Debug/Release configuration. Disabled `/mcp`
requests return 404. Restart the server after changing settings.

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

Missing/invalid MCP identity settings prevent startup when enabled; an invalid
application-wide `UiBaseUrl` prevents startup if supplied. A missing user or
organization produces a server configuration error on requests. An existing user
without current organization access receives a tool permission error; there is
no administrator or first-account fallback.

## Codex setup

Follow the [official Codex MCP documentation](https://developers.openai.com/codex/mcp).
Add this to the Codex host's MCP configuration:

```toml
[mcp_servers.stepwise]
url = "https://your-stepwise-api.example/mcp"
```

No authentication headers or MCP login are needed. The URL must be reachable from
the actual Codex host, with a certificate that host trusts. For a remote development
machine, use an existing forwarded endpoint if localhost points at a different host.

For Aspire development, start the worktree with `aspire start --isolated
--apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive`, wait for
`server` and `ui`, and use `aspire describe --format Json --apphost
StepWise.AppHost/StepWise.AppHost.csproj --non-interactive` to discover allocated
API and UI URLs. Select IDs from the running application/database. Configure MCP
for the server, then restart that resource. See the repository startup guide for
search enablement and resource lifecycle commands.

## MCP Inspector

The AppHost includes an explicitly started `mcp-inspector` resource in run mode.
Install workspace dependencies with `pnpm install`, enable MCP as described above,
then start Inspector from the Aspire dashboard or with:

```bash
aspire resource mcp-inspector start --apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive
aspire wait mcp-inspector --apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive
```

Open the resource's `http` endpoint, connect to the preconfigured server, and open
**Tools** to inspect or invoke `search_pages` and `get_page`. The root `mcp:inspect` script runs
the pinned Inspector package; Aspire supplies the server endpoint and Node's
development certificate trust. Inspector's HTTP, sandbox, and app-origin listeners
use separate Aspire-allocated, proxyless ports so its origin checks use the same
port the browser visits. Its API-token protection remains enabled; secrets stay
in memory for this development session, and browser auto-opening is disabled.

Inspector does not enable MCP or choose a user for the server. Stop it independently
using `aspire resource mcp-inspector stop --apphost
StepWise.AppHost/StepWise.AppHost.csproj --non-interactive`. It is not added when
publishing the AppHost.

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
MCP's fixed account does not sign the browser in. Title-only search matches may
include unpublished pages; `get_page` clearly reports that they are unpublished.
