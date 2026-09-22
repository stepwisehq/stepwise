# Storybook in isolated worktrees

Status: Complete  
Scope: start Storybook, verify browser access, and integrate its lifecycle and ports with Aspire.

## Implementation

- Added an on-demand, run-mode-only `storybook` JavaScript resource using the existing pnpm integration. It can start without waiting for the backend.
- Aspire supplies Storybook's native `SBCONFIG_PORT`: regular runs expose port 6006, while isolated runs allocate independent proxy and process ports.
- Disabled automatic browser opening, version checks, release notes, and telemetry in the development script. Storybook 7.0.9's startup network request crashed in node-fetch 2.6.8 under the installed Node 24 runtime.
- Documented resource startup, readiness, endpoint discovery, shutdown, and standalone use in the root README.

## Validation and review

- Installed dependencies with `pnpm install --frozen-lockfile` without changing the lockfile.
- `aspire start --isolated` built and started the modified AppHost successfully.
- Started the Storybook resource and waited for readiness. Its public endpoint was port 46187 and its process port was 46479, alongside the standalone server on 6006.
- Loaded the Storybook sidebar, controls, Button Primary, and Button Sizes on the standalone server. Loaded Checkbox and Tabs through Aspire's endpoint; a dispatched click selected Empire and displayed its matching panel.
- The index contained 81 stories and 44 documentation entries. This was a representative browser smoke check, not validation of every story.
- Reviewed the resource's run-mode boundary, explicit startup, native port configuration, and scoped lifecycle. `git diff --check` passed.

See [retro.md](./retro.md) for browser automation observations and follow-ups.

## Connected-story follow-up

The initial smoke check covered rendering, not server connectivity. The follow-up
found three shared failures: missing server service discovery on the resource,
Storybook 7 replacing Vite's proxy configuration, and the story client importing an
absent local JWT file while hard-coding port 5000.

- Added the server resource reference and shared the app's proxy factory with
  Storybook's `viteFinal` hook, preserving API and SignalR routes.
- Changed the story client to the browser origin and added a shared Storybook
  loader to client-backed stories. It uses the existing development login endpoint
  with the Developer persona and selects the returned organization.
- Timing and variance stories now use the selected organization for their requests.
- No Secrets feature code or server authentication behavior changed.

Validation after the isolated restart:

- Storybook at `http://localhost:46347` received the server address
  `https://localhost:46609` through Aspire service discovery.
- Workflow Timing issued successful HTTP 200 requests for auth discovery,
  development login, and workflow timings through Storybook's API proxy.
- An authenticated runbook-list request through the shared client succeeded.
- SignalR negotiation through `/hub/doc/negotiate` returned HTTP 200 and advertised
  WebSockets, ServerSentEvents, and LongPolling. A full document collaboration
  session was not tested.
- The database was empty; empty list/chart results are expected.
- All four existing UI tests passed; `git diff --check` passed.
