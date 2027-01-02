# React Settings and connected apps

Started: 2026-12-22

Status: Complete. Implementation, validation and independent review finished. See the [retrospective](retro.md).

## Agreed scope

- **Account menu → Settings** opens a React Aria dialog about 20px from the edges. The current workspace stays mounted at its existing URL. Sections sit on the left or above the content on a narrow screen.
- **Account** opens by default. Show the signed-in avatar and username read-only and share the browser-local System/Light/Dark preference with the existing utility bar picker. Keep that shortcut.
- **Connected apps** lists the person's connections by app and organization. Confirm before disconnecting all devices for a connection. Cover loading, disabled, empty, failed fetch and uncertain write states. Keep the documented `/connect/apps` link.
- **Consent** is a standalone React page, not another modal. Show client, account, organization, resource, published-page access and effective lifetime. Explain renewal after sign-out and the rolling renewal window only when requested. Allow approval and denial.
- No profile editing, server-stored appearance, per-device management, client catalog, organization switcher, new scopes, database changes or token protocol changes.

## Implementation

1. [Settings](../../../StepWise.UI/src/screens/settings/Settings.tsx) uses vertical tabs. The direct entry redirects through sign-in as needed to `/settings/connected-apps` outside the workspace. Organization loading still starts at login, in parallel with workspace resolution. [Connected apps](../../../StepWise.UI/src/screens/settings/ConnectedApps.tsx) uses TanStack Query and the generated [StepWise client](../../../StepWise.UI/src/client/StepWiseClient.ts) for the issuer-restricted account API, independent of the current organization. The list returns antiforgery data and the existing grants. Confirmed disconnect returns 204; an uncertain result prompts a reload, never an automatic retry.
2. [Consent](../../../StepWise.UI/src/screens/auth/Consent.tsx) replaces the second Razor page. The [OAuth controller](../../../StepWise.Server/src/ConnectedApps/ConnectController.cs) redirects the browser to `/auth/consent` with only the client ID and cached request URI. The generated client loads details from the [read-only consent API](../../../StepWise.Server/src/ConnectedApps/Controller.cs), where OpenIddict restores and validates the cached request. If sign-in or eligibility is missing, the server signals a full browser continuation before consuming the request. A native form POST binds the decision to the current account, organization and cached request. OpenIddict still delivers the callback. See [operating notes](../../../StepWise.Server/src/ConnectedApps/README.md) for deployment requirements.
3. Each widget owns its padding so the [utility bar](../../../StepWise.UI/src/screens/shell/UtilityBar.tsx) can host edge-to-edge content. [ThemeQuickit](../../../StepWise.UI/src/components/widgets/quickits/ThemePicker.tsx) adds the inset around the same unpadded picker used in Account.

The controllers share [consent eligibility and interaction checks](../../../StepWise.Server/src/ConnectedApps/ConsentService.cs). The [issuer and cached-request guards](../../../StepWise.Server/src/ConnectedApps/ConnectedAppsMiddleware.cs) run before authentication because OpenIddict can answer before MVC.

## Validation and review

- Full .NET solution excluding `RealInference`: 501 passed, three skipped, no failures.
- Three independent planning reviews covered correctness, simplicity and architecture. A focused recheck clarified account binding. The design protects the workspace document against framing, not just the endpoints, and keeps consent redirects out of fetch. A separate server-rendered React bootstrap would avoid a round trip but require extra Vite and published asset handling.
- Three fresh implementation reviews covered correctness, simplicity and architecture. Focused rechecks covered browser-independent access, timeouts and organization loading. Direct links now show the shared Connected apps panel without making dismissal depend on a workspace. A stalled disconnect becomes unconfirmed after 30 seconds.
- UI build passed; 137 UI tests passed, one skipped. Isolated Aspire and Chromium checks covered desktop and narrow screens, shared theme preference, keyboard focus return, disabled, empty and failed loads, direct access, cancellation, unconfirmed disconnect and recovery. At 375px, the existing workspace header can push the account menu offscreen. The header layout is unchanged; that issue is outside the Settings MVP.
- A local loopback client exercised login, denial, replay, both approval modes, code exchange, MCP initialization and rejection of both sessions and refresh after disconnect. Checked document headers and the browser flow through Vite and ASP.NET serving the built UI. The hosted Connected Apps/MCP tests passed, including membership loss. No external identity provider or live Codex client was needed for these checks.
- Review follow-up: regenerated the client from the running server and passed the API drift check, UI build, UI tests and .NET suite above. Chromium verified the widget insets, disabled and failed reads, retry, denial and approval callbacks, and real disconnect after a simulated conflict. Added coverage for disabled and off-issuer API access and for limiting the consent API to reads of cached requests.
- Restored the original login-time organization requests. A browser check with delayed API responses confirmed that the organization list starts before the default workspace lookup finishes, and that page loading does not wait on the list. Checked both the home route and a direct workspace link.
- Controller cleanup: the .NET and UI suites above passed again, including disabled and off-issuer checks for both MVC and OpenIddict routes. Recaptured OpenAPI and regenerated the Hey API client. Only the list item DTO name changed in the contract. Verified listing, the JSON conflict response for a nonexistent grant, and discovery through the running UI.
