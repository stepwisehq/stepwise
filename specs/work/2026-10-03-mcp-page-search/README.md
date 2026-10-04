# Phase 1: MCP page search

## Status

- Started: 2026-10-03.
- Status: Complete; existing semantic test limitations recorded below.
- Scope: One read-only MCP tool establishing conventions and the foundation for further tools.
- Acceptance client: Codex.
- Endpoint, fixed request context, tool, tests, setup documentation, and real Codex acceptance completed.

## Outcome and agreed decisions

Codex connects to StepWise over stateless Streamable HTTP at `/mcp` and searches accessible pages, including pages with associated workflows.

- Use the official C# MCP SDK inside the existing .NET application.
- Expose one read-only tool: `search_pages`.
- Use one server-configured, existing user and organization for all MCP calls. Each connection therefore operates within that same organization.
- Require no MCP authentication and impose no environment restriction. Every caller receives the configured account's application access.
- Enforce that configured user's current application permissions.
- Preserve existing page search behavior, ranking, indexing, and semantic fallback.
- Keep the feature minimal: concrete feature registration, request-scoped context, application-service reuse, and a stable tool contract.

These decisions supersede the initial brief's `search_runbooks` name, runbook-only scope, development identity restriction, and production disablement. Pages are the primary model; a page is also a runbook when it has an associated workflow. No runbook-only search filter is needed.

## Existing architecture and research

- Follow [server feature conventions](../../server-feature-conventions.md). [Program.cs](../../../server/src/Program.cs) explicitly composes feature registration, middleware, and endpoints and loads configuration with the `SW_` environment prefix.
- [PageService.Search](../../../server/src/Pages/PageService.cs) is the permission-bearing entry point. It checks `PageOperations.List` and delegates to [PageSearchService.SearchAsync](../../../server/src/Search/PageSearchService.cs).
- Existing search includes ordinary pages and runbooks, combines keyword and optional semantic candidates, and returns at most ten results. Preserve existing title/body indexing and currently searchable draft titles. Implementation inspection corrected the planning assumption: creation currently does not index a title; rename indexes titles and publication indexes bodies. This change preserves that behavior.
- Current [page authorization](../../../server/src/Pages/Authorization.cs) is organization-based. Do not invent new workspace or page ACLs for this feature.
- [PageFtsDto](../../../server/src/Pages/PageDto.cs) provides page ID, name, organization, workspace, snippet, and `IsRunbook`. Existing snippets may contain highlight markup or HTML entities; convert only the MCP output to plain text.
- [PageSearch UI](../../../ui/src/components/widgets/PageSearch/PageSearch.tsx) uses the canonical route `/{orgId}/{workspaceId}/{pageId}`. Links use the request base by default; deployments with a separate UI host can configure the shared application-wide UI origin.
- Reuse [AuthService.GetClaimsPrincipalFor](../../../server/src/Auth/AuthService.cs), the normal [claims factory](../../../server/src/Auth/SwUserClaimsPrincipalFactory.cs), [UserAccessor](../../../server/src/Auth/UserAccessor.cs), and [OrgAccessor](../../../server/src/Organizations/OrgAccessor.cs).
- Existing [organization middleware](../../../server/src/Organizations/OrganizationsFeature.cs) selects an organization from `x-sw-org-id`; the MCP boundary must replace that selection with its configured organization.
- [DevelopmentAuthentication](../../../server/src/Auth/DevelopmentAuthentication.cs) provisions local personas only in Debug + Development. They are convenient local accounts, not an MCP availability gate or restriction on configured users.
- The official `ModelContextProtocol.AspNetCore` package was inspected at version 2.2.0. It supports explicit `HttpServerSessionMode.Stateless`; its stateless handler uses `HttpContext.RequestServices` and disables additional per-message scopes. Confirm the selected package API during implementation and preserve that request-scope behavior.
- [Integration fixtures](../../../test/src/Integration/WebApplicationFactory.cs) provide real PostgreSQL and environment selection. Existing [authorization test context](../../../test/src/Integration/AuthorizationTestContext.cs) primarily injects claims and intentionally lacks persisted memberships; MCP tests need real membership records.

## Implementation steps

### 1. Add the MCP feature

1. Add `ModelContextProtocol.AspNetCore` using central package management in [Directory.Packages.props](../../../Directory.Packages.props) and [StepWise.Server.csproj](../../../server/StepWise.Server.csproj). Version 2.2.0 was verified during planning.
2. Keep shared MCP registration, options, and context initialization under `server/src/Mcp/`. Feature tools and their tests belong to their feature, with page search under `server/src/Pages/Mcp/`. Keep related simple types together; avoid unnecessary file fragmentation.
3. Compose registration and endpoint mapping explicitly in [Program.cs](../../../server/src/Program.cs).
4. Configure stateless Streamable HTTP at `/mcp` and explicitly register the tool type. Use the SDK's transport and protocol behavior.
5. Do not add a custom tool registry, base classes, feature-discovery framework, or session store.

### 2. Establish request-scoped context

Depends on step 1.

| Setting | Purpose |
| --- | --- |
| `Mcp:Enabled` | Explicit opt-in, default disabled, independent of environment/build configuration |
| `Mcp:UserId` | Existing account whose current permissions apply |
| `Mcp:OrganizationId` | Organization searched by every call |
| `UiBaseUrl` | Optional application-wide UI origin/base path; defaults to the request base |

1. Validate required settings when enabled. Follow existing configuration conventions, including `SW_Mcp__...` overrides.
2. On each MCP request, build the configured user's real principal through `AuthService.GetClaimsPrincipalFor` and populate the existing user and organization accessors using the SDK's HTTP request scope.
3. Keep context initialization specific to MCP and ordered after existing authentication/organization middleware. Client headers and cookies cannot change the configured identity or organization.
4. Resolve current permissions for each request rather than caching a principal across requests. Missing accounts or organizations produce clear configuration failures; never fall back to an administrator or first account.
5. When disabled, `/mcp` returns 404 without falling through to the SPA.
6. Keep this boundary concrete and local. Future authentication replaces context initialization while tools keep using the same services and accessors. Do not build that future authentication now.

### 3. Implement `search_pages`

Depends on step 2.

Call the existing authorized `PageService.Search` with the scoped organization and request cancellation token. No search algorithm, filtering, or shared-service extraction changes are planned.

| Contract | Behavior |
| --- | --- |
| Input | Required `query` string; trim surrounding whitespace |
| Blank query | Clear tool error asking for search text |
| Results | Existing ranking, maximum ten pages |
| Output | Structured object with a `results` array |
| Result fields | `id`, `name`, `excerpt`, `url`, `isRunbook` |
| Identifier | Existing page ID |
| Excerpt | Plain text derived from the existing snippet, capped at 300 characters |
| URL | `PageService.GetUrl` resolves the named page route using the shared link generator |
| Runbook flag | Existing workflow association, as represented by the search result |
| No matches | Successful response with `results: []` |
| Access denied | Understandable tool error |
| Unexpected failure | SDK's sanitized error handling and existing server diagnostics |
| Cancellation | Propagate through the existing service |

Use structured output and a read-only annotation. Keep response records and conversion logic with the tool. Do not add a configurable result limit, arbitrary query-length cap, generic response envelope, or custom error framework. Retain normal SDK handling for protocol errors and malformed argument types.

### 4. Verify the foundation and behavior

Tests accompany steps 1–3; transport verification depends on a working tool.

Reuse existing PostgreSQL integration infrastructure, creating real users and persisted organization memberships for MCP context tests. Keep focused tests alongside feature code with `.test.cs` suffix, and transport integration tests alongside existing integration tests.

Cover:

- Official SDK HTTP client discovery and invocation of `search_pages`, with only the intended tool registered.
- Ordinary pages and workflow-associated pages both appear with correct fields, excerpts, and links.
- Configured organization isolation and configured user authorization; incoming organization headers cannot override the selected context.
- Blank query errors, successful unmatched queries, bounded result output, and excerpt normalization.
- Repeated requests correctly resolve their request-scoped context.
- Enablement outside Development and disabled endpoint 404 behavior without SPA fallback.

Reuse existing [search unit tests](../../../server/src/Search/PageSearchService.test.cs), [keyword integration tests](../../../test/src/Integration/KeywordIndexing.test.cs), and [semantic integration tests](../../../test/src/Integration/SemanticIndexing.test.cs) for unchanged ranking and fallback behavior rather than duplicating those suites for MCP.

Run relevant tests and a Release build with `-m:1`. Use behavior-focused assertions and real EF Core/PostgreSQL. Report actual validation outcomes and any limitations here.

### 5. Document setup and verify with Codex

Depends on steps 3–4. Documentation may be drafted alongside implementation.

1. Add a short MCP feature README and link it from the repository [README](../../../README.md).
2. Document enablement, selecting an existing user and organization, the UI base URL, the tool contract, and common configuration failures. State plainly that all callers use the configured account without MCP authentication.
3. Follow the existing Aspire startup and endpoint-discovery workflow. Use isolated AppHost operation in this worktree, wait for resources, and discover allocated URLs rather than assuming ports. Read the applicable Aspire skill before operating the app.
4. Document Codex's `mcp_servers.stepwise` Streamable HTTP configuration with the reachable server URL ending in `/mcp`. No authentication headers are needed. See [official Codex MCP documentation](https://developers.openai.com/codex/mcp).
5. Use Codex against real development data to verify discovery, a search returning ordinary pages and runbooks, an unmatched search, and opening a returned StepWise link. Verify from the actual Codex host; use reachable URLs or existing forwarding as needed.
6. Record automated checks and actual client verification here. Distinguish successful SDK integration tests from an actual Codex acceptance check; do not report an unperformed check as passed.
7. Update status as work progresses and add `retro.md` beside this record at completion for meaningful lessons and follow-ups.

## Scope and implementation handoff

One Phase 1 change set establishes the endpoint, fixed caller context, one tool, tests, and setup guide. No authentication implementation, client-selected organizations, mutations, outbound MCP integrations, new permission model, pagination, new search filters, or additional tools.

The user approved implementation in a new GPT-6.1 Sol chat in the same session and workspace. Follow [AGENTS.md](../../../AGENTS.md), use modern C# and existing feature conventions, and favor a thin adapter over existing application behavior. Do not treat the earlier planning-only restriction as applying to that implementation chat. No new worktree is requested. Commit/push/PR creation is not part of this handoff.

## Validation and review record

### Implementation

- Added centrally managed `ModelContextProtocol.AspNetCore` 2.2.0 and explicit
  registration/middleware/endpoint composition in Program.
- Added [MCP feature](../../../server/src/Mcp/McpFeature.cs) with startup option
  validation, opt-in enablement, fixed request identity/organization, explicit
  stateless HTTP transport, and disabled endpoint 404 behavior.
- Added [page search tool](../../../server/src/Pages/Mcp/PageSearchTool.cs): one
  explicitly registered read-only tool, structured results, trimmed query,
  understandable blank/access errors, plain-text bounded excerpts, and UI links.
  `PageService.Search`, search algorithms, filters, and indexing are unchanged.
- Confirmed the selected SDK's actual package source at repository commit
  `6fa3825973949a9c4f0cd8af344e15a8db09dc35`: stateless requests set
  `mcpServerServices = context.RequestServices` and `ScopeRequests = false`.
- Added tests alongside the feature and HTTP client integration tests using
  real PostgreSQL, `UserManager` users, and persisted memberships. These verify
  context replacement, current permissions after membership removal, page/runbook
  results, publication excerpts, schema, no matches, blank queries, limits,
  configuration failures, and disabled routing. Enabled tests run in `Test`,
  outside Development.
- Added [setup guide](../../../server/src/Mcp/README.md) and repository README link.

### Automated validation

- `dotnet test server/StepWise.Server.csproj -m:1 --filter
  'FullyQualifiedName~StepWise.Mcp|FullyQualifiedName~PageSearchServiceTests'`:
  **19 passed**, including the unchanged ranking/fallback unit tests.
- `dotnet build StepWise.AppHost/StepWise.AppHost.csproj -m:1 --configuration Release`:
  **passed**, including the server; **16 existing warnings, zero errors**.
- `dotnet test test/StepWise.Server.Test.csproj -m:1 --filter
  'FullyQualifiedName~McpPageSearchTests|FullyQualifiedName~KeywordIndexingTests|FullyQualifiedName~SemanticIndexingTests'`:
  **20 passed, 2 failed**. All eight new MCP HTTP tests and both keyword tests
  passed; ten existing semantic cases passed, including fallback/cancellation.
  The two failing existing semantic cases expect results below the unchanged
  default similarity cutoff of 0.55: `Search_UsesBestPublishedChunkAndKeepsResultsUniqueAndTenantIsolated`
  deliberately assigns an opposite query vector and expects it to be returned;
  `DisablePublishReenable_RemovesStaleSemanticContentAndReusesUnchangedVectors`
  expects an unrelated unchanged page for a retired-content query. Investigation
  with a test-only cutoff override is recorded below.
- Reran just those two failing semantic cases using
  `SW_Search__MinSemanticSimilarity=0 dotnet test test/StepWise.Server.Test.csproj
  -m:1 --no-build --no-restore --filter
  'FullyQualifiedName~Search_UsesBestPublishedChunkAndKeepsResultsUniqueAndTenantIsolated|FullyQualifiedName~DisablePublishReenable_RemovesStaleSemanticContentAndReusesUnchangedVectors'`:
  **2 passed**. This confirms the mismatch with the current cutoff. No production
  setting, shared search service, or existing semantic test was changed.
- `git diff --check`: passed.

Initial validation required fixture corrections: create users through Identity
so they have security stamps, treat omitted SDK `isError` as success, and index
draft fixtures through the existing rename path. Starting the acceptance AppHost
while an Aspire test fixture was running caused the CLI to stop the same-path
test AppHost, interrupting the semantic run. Acceptance and final integration
validation are therefore run sequentially. A Debug `--no-restore` attempt after
Release restore also used Release assets without test dependencies; rerunning
with restore corrects that build-state issue.

### Real Codex acceptance

**Passed using the actual Codex CLI on the SSH development host**, with temporary
per-invocation `mcp_servers.stepwise.url`, no authentication headers, and no
persistent Codex configuration changes.

- Started the selected AppHost with `aspire start --isolated --no-build`, supplied
  disposable database parameters, disabled semantic inference for this smoke
  check, waited for `server` and `ui`, and discovered their allocated URLs.
- Selected the existing provisioned Developer account and Development organization
  from the running application; these are acceptance fixtures, not feature gates.
- Created and indexed an ordinary guide and a workflow-associated runbook in the
  isolated application's real PostgreSQL database.
- Codex discovered `mcp__stepwise__search_pages`. Query `MCP acceptance` returned
  both records with structured content and the correct `isRunbook` values.
  Query `zzzzunmatchedacceptancezzzz` returned successful `{"results":[]}`.
- The allocated MCP endpoint was `https://localhost:45677/mcp`; UI links used
  `https://localhost:45505/1/1/{pageId}`. These are temporary acceptance URLs,
  not setup defaults or enduring links.
- Opened both URLs returned by Codex in local headless Chromium with a normal
  StepWise login; both returned HTTP 200 and displayed the editor/account menu.
  The browser check allowed the local developer certificate because Playwright's
  request client did not trust it. Codex connected normally without a TLS bypass.
- Stopped the selected validation AppHost and restored the temporary Development
  MCP settings byte-for-byte. The unrelated running worktree AppHost was preserved.

The Codex IDE/desktop client and cross-machine forwarding were not exercised.
The Codex smoke test used keyword search; unchanged real-model semantic behavior
is covered by the PostgreSQL/TEI integration suite. No remote CI, commit, push,
or PR was performed.

### Review and cleanup

Reviewed the feature against the agreed tool contract, explicit composition,
request-scope behavior, and shared-service reuse. No search filters, search-service
refactors, environment/Debug gate, or MCP authentication were introduced.
Final `git diff --check` passed. No validation-owned AppHost remains running;
the unrelated worktree AppHost still runs. The working changes are uncommitted.

### URL ownership refinement (superseded below)

User feedback moved canonical page URL construction into
[PageService.GetUrl](../../../server/src/Pages/PageService.cs). The MCP tool
supplies its configured UI base URL and page identifiers, then returns the
service-owned link unchanged. Excerpt conversion remains with the MCP contract.
No new routing abstraction or configuration was added, and the resulting URLs
remain identical, including UI base paths and trailing-slash handling.

- MCP feature/unit tests: **10 passed**.
- MCP HTTP integration tests: **8 passed**, including canonical links with a UI
  base path and trailing slash.
- Release AppHost/server build with `-m:1`: **passed**, 16 existing warnings,
  zero errors. `git diff --check` also passed.
- Earlier real Codex/browser acceptance was not repeated for this ownership-only
  change; the HTTP integration suite verifies the resulting links.

### Reuse of ASP.NET link generation (origin API superseded below)

Further user feedback replaced the static URL interpolation with ASP.NET's
`LinkGenerator`, using the existing
[HttpContextLinkGenerator](../../../server/src/Api/HttpLinkGenerator.cs).
[PagesFeature](../../../server/src/Pages/PagesFeature.cs) now explicitly maps
the named `PageView` SPA fallback route. Program composes that mapping alongside
the other page endpoints and retains the general SPA fallback.

`PageService.GetUrl(result)` resolves the named route using the current request's
scheme, host, and base path. An optional base URI overrides those components;
MCP passes its existing configured UI origin. The generator handles route binding
and URL escaping. No separate UI generator, new configuration, or page database
lookup was added. This supersedes the earlier static-helper implementation.

Added integration coverage for the request base URL, a separate UI origin,
base paths with a trailing slash, and an escaped base path. The implementation
uses the URI's authority for host conversion so an implicit HTTPS default port
is not added to returned links.

- MCP HTTP and page-link integration tests: **12 passed**.
- MCP feature/unit tests: **10 passed**.
- Release AppHost/server build with `-m:1`: **passed**, 16 existing warnings,
  zero errors. `git diff --check` passed.
- The earlier real Codex/browser acceptance was not repeated for this refinement;
  the HTTP suite verifies the generated MCP links through the official SDK.

### Final URL ownership and shared origin configuration

Further user feedback removed origin arguments from the page-service API and
made UI origin configuration an application concern. There is no Pages-specific
or MCP-specific base URL. The optional root `UiBaseUrl` is bound through existing
[StepWiseOptions](../../../server/src/Configuration/StepWiseOptions.cs).
[HttpContextLinkGenerator](../../../server/src/Api/HttpLinkGenerator.cs) resolves
UI links from that setting, or the request's scheme, host, and base path when
unset. Existing API action links continue using the request origin.

[PageService.GetUrl](../../../server/src/Pages/PageService.cs) accepts only the
page search result and returns a `Uri`. The MCP adapter serializes its absolute
URI without changing it. ASP.NET still owns named-route binding and escaping;
there is no separate UI generator or page lookup. This supersedes the earlier
caller-supplied origin and MCP UI configuration described above.

- Focused MCP and shared UI configuration unit tests: **12 passed**.
- MCP HTTP and page-link PostgreSQL integration tests: **12 passed**, including
  default request origin, separate UI origin, trailing slash, and escaped path.
- Final Release AppHost/server build with `-m:1`: **passed**, 16 existing warnings,
  zero errors. Final `git diff --check`: **passed**.
- Real Codex/browser acceptance was completed before these URL refinements.
  The final URL configuration and `Uri` return type were verified automatically;
  the final revision was not rerun through Codex. Earlier semantic test limitations
  remain unchanged.

### Feedback and feature ownership — 2026-10-04

- Moved the page-search tool and its tests into [Pages/Mcp](../../../server/src/Pages/Mcp/),
  using the `StepWise.Pages.Mcp` namespace. Shared transport, options, middleware,
  and endpoint mapping remain in [Mcp](../../../server/src/Mcp/). Program explicitly
  registers the page tool through the SDK builder; shared infrastructure no longer
  references a product feature's tool. Documented this placement in server conventions.
- Fixed excerpt conversion to remove only the `<b>`/`</b>` highlights emitted by
  keyword search. Literal comparisons such as `load < 10 and uptime > 5` are
  preserved, with a regression case using the reported PostgreSQL snippet.
- Removed the null-UI-option default test, disabled-MCP-options test, and the
  twelve-page result-limit integration test per feedback. Existing HTTP coverage
  retains request-base links and disabled endpoint behavior. The earlier bounded
  output test criterion is superseded by this feedback; shared search remains unchanged.
- Focused unit tests (`StepWise.Mcp`, `PageSearchToolTests`, `UiLinksTests`):
  **11 passed**. MCP HTTP and page-link PostgreSQL integration tests: **11 passed**.
- Release AppHost/server build with `-m:1`: **passed**, 16 existing warnings,
  zero errors. `git diff --check`: **passed**. All four feedback comments resolved.
- Real Codex acceptance was not repeated for this revision; official SDK HTTP
  discovery and invocation verify explicit registration after the move. Earlier
  semantic test limitations remain unchanged.

### Aspire-managed UI origin — 2026-10-04

- Wired the server's `SW_UiBaseUrl` to `ui.GetEndpoint("http")` in
  [AppHost](../../../StepWise.AppHost/AppHost.cs). Aspire resolves the allocated
  scheme and port; manual UI-origin configuration is no longer needed for Aspire.
- `dotnet build StepWise.AppHost/StepWise.AppHost.csproj -m:1 --configuration Debug
  --verbosity quiet`: passed with 18 existing warnings and zero errors.
- Restarted this worktree's isolated AppHost with MCP enabled and semantic search
  disabled. Both server and UI became healthy; the server's resolved `SW_UiBaseUrl`
  matched the UI endpoint exactly.
- Updated the SSH host's Codex `stepwise` connection for the new API endpoint.
  A fresh Codex process called the native `search_pages` tool and received both
  newly seeded demo pages, with links using the allocated UI origin.
- Requested both exact returned URLs and confirmed HTTP 200 with the StepWise
  HTML shell. This check did not exercise authenticated browser rendering.
- `git diff --check`: passed. The app remains running for the user's interactive
  testing; other worktree AppHosts were not stopped. Allocated ports and the
  isolated demo database are temporary and can change on restart.

### Aspire-managed MCP Inspector — 2026-10-04

- Added the optional `mcp-inspector` JavaScript resource alongside Storybook in
  AppHost run mode. It uses `WithExplicitStart`, waits for the server, and receives
  the allocated HTTPS `/mcp` URL as an endpoint expression.
- Pinned Inspector 2.9.0 as a root development dependency with a `mcp:inspect`
  pnpm script and lockfile. Updated the Node 22 minimum to 22.19, as required by
  Inspector. Removed the root package-manager declaration's obsolete SHA-1 suffix
  because Aspire rejects that hash format; pnpm remains pinned to 8.15.4.
- Aspire allocates independent proxyless HTTP, sandbox, and app-origin ports.
  Its JavaScript integration automatically supplies `NODE_EXTRA_CA_CERTS` using
  the development certificate bundle. Inspector retains token protection, uses
  in-memory secret storage, and does not auto-open a browser.
- Documented dashboard and CLI start/stop instructions in the repository and MCP
  setup guides. Inspector remains absent from publishing and does not enable MCP
  or change the configured caller.
- Validation: Debug AppHost build passed (18 existing warnings, zero errors),
  `pnpm install --frozen-lockfile --ignore-scripts` passed, and `git diff --check`
  passed. Inspector was `NotStarted` after AppHost startup, then became healthy
  when explicitly started through Aspire.
- Opened the plain dashboard HTTP URL in both the shared browser and fresh
  headless Chromium. The Inspector connected over HTTPS with Aspire's certificate
  trust, advertised `search_pages`, and executed a `cats` query returning the
  existing `New Stuff` page with the newly allocated UI URL. No copied token URL,
  machine-specific certificate path, or TLS bypass was needed.
- Preserved the isolated database with a full PostgreSQL dump/restore around the
  AppHost restart. All three original page IDs and names remain intact, including
  the user's `New Stuff` page. The first database-level restore attempt was blocked
  by an Aspire health-check connection; restoring objects into the fresh database
  with the server stopped succeeded.
- Restarted with normal Development semantic-search settings and confirmed the
  embedding resource healthy and `SW_Search__SemanticEnabled=True` on the server.
  Existing content published while semantics were disabled was not republished or
  backfilled as part of this Inspector setup.
- Updated Codex's `stepwise` URL for the new server endpoint. The selected AppHost
  and managed Inspector remain running for the user; the old standalone Inspector
  is no longer listening. Other worktree applications were left alone.
