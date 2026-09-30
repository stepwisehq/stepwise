# StepWise Playwright MVP implementation plan

Status: Agreed scope; ready for implementation. Implementation has not started.

## Objective and decisions

Create a local TypeScript end-to-end testing foundation in `StepWise.Playwright`, named `@stepwisehq/playwright`, using Playwright Test and pnpm. Attach to an already-running isolated Aspire stack and exercise the real UI, server, PostgreSQL, and supporting services.

The user selected the local E2E foundation rather than including CI or automatic stack management. The user explicitly requested Playwright best practices, including fixtures and consideration of page objects. This plan includes test-scoped fixtures and small composed page objects from the start.

Deliver five independent journeys: visible development login with reload persistence, logout, Administrator access, Developer denial, and runbook rename persistence. The persistence journey uses API setup, UI rename, reload, and API verification.

## Architecture

| Layer | Responsibility |
| --- | --- |
| Tests | Express user journeys and assert their outcomes. |
| Page objects | Own semantic locators and reusable UI actions. |
| Fixtures | Compose dependencies, authenticate, provision records, and clean up. |
| API helpers | Make the few HTTP requests needed for setup and verification. |
| Aspire | Own startup, dependencies, readiness, and shutdown. |

Use Playwright's built-in browser/context/page lifecycle and `test.extend`. Fixtures for authentication, mutable data, and page objects are test-scoped and instantiated only when requested. Keep plain unauthenticated fixtures available for login/logout coverage. Browser contexts must never be shared between tests.

Use small page objects that compose Playwright `Page` and `Locator` types. Keep business assertions in tests; page objects may wait for the operation they initiate to complete. Avoid base-class hierarchies, custom browser wrappers, generic repositories, and a page object for every component. Do not import UI stores or call application internals from browser tests.

## Repository evidence and constraints

- The main UI is React/Vite, with Blazor administration under `/admin`. [createServerProxy](../../../ui/vite.config.ts) forwards API, admin, file, and SignalR requests. Both browser and fixture requests use the discovered public UI origin.
- The [AppHost](../../../StepWise.AppHost/AppHost.cs) supports randomized ports and disposable PostgreSQL for isolated runs. The test package will not implement an application launcher or Playwright `webServer` configuration.
- [DevelopmentAuthentication.IsAvailable](../../../server/src/Auth/DevelopmentAuthentication.cs) requires Debug + Development. The three personas share one development organization and default workspace.
- [PostDevelopmentLogin](../../../server/src/Auth/Controller.cs) accepts an allowlisted persona ID, requires matching `Origin`, and issues normal `AUTH` and `AUTH_CLIENT` cookies. No fabricated cookies or bearer-token shortcuts are needed.
- The server waits for the real Ollama embedding model, and runbook indexing can call it. Retain that dependency; separate application readiness from browser-test timeouts.
- [WorkspaceCtx.createRunbook](../../../ui/src/stores/WorkspaceCtx.ts) currently hard-codes workspace `1`, and [RunbookStore.load](../../../ui/src/stores/Runbook.ts) lists runbooks by organization. The MVP therefore provisions a specific workspace/runbook through APIs and scopes assertions to the owned runbook, rather than testing UI creation or assuming workspace-filtered lists.
- [Workspace creation/listing](../../../server/src/Workspaces/Controller.cs) passes integer resources to handlers expecting `OrgKey`. [AddStepWiseWorkspaces](../../../server/src/Workspaces/WorkspacesFeature.cs) registers only the general workspace handler, omitting the existing create/list handlers. Creation also returns an entity rather than its declared DTO and supplies `id` instead of the `workspaceId` action route value. These are source findings to reproduce with focused regression tests before fixing.
- [RunbookRenameModal](../../../ui/src/components/widgets/RunbookList/RunbookItemMenu.tsx) closes before its save promise completes. Dialog disappearance alone does not prove persistence.
- The existing [integration fixture](../../../test/src/Integration/WebApplicationFactory.cs) provides real PostgreSQL with an in-process server. Reuse it for backend regression checks, not as the network server for Playwright.

## Phase 1: Package and configuration

1. Create an ESM pnpm workspace package at `StepWise.Playwright` with pinned `@playwright/test`, TypeScript, and Node types compatible with the repository's Node 24 tooling. Install matching Chromium binaries through Playwright.
2. Add the package to [pnpm-workspace.yaml](../../../pnpm-workspace.yaml) and use the existing [pnpm-lock.yaml](../../../pnpm-lock.yaml). Do not create a second lockfile or a C# wrapper project.
3. Add strict TypeScript configuration and a separate `tsc --noEmit` check. Configure `testDir` explicitly to prevent discovering existing UI tests.
4. Configure Chromium, `workers: 1`, `fullyParallel: false`, and zero retries. Tests remain independent; do not use serial groups to create ordered test dependencies. Enable `forbidOnly` when running in CI, without introducing a CI job.
5. Require `STEPWISE_UI_ORIGIN`, validated as an HTTP(S) origin without credentials, query, or path beyond `/`. Fail with a useful message if missing or malformed; never guess a fixed port. Use it as `baseURL`.
6. Keep TLS verification enabled by default. Support explicit `STEPWISE_IGNORE_HTTPS_ERRORS=true` for a local development certificate that the browser does not trust. Apply the setting consistently to browser and fixture requests.
7. Add package scripts for test, UI mode, debug, type-check, and report. Add root scripts `test:e2e`, `test:e2e:ui`, `test:e2e:debug`, `test:e2e:typecheck`, and `test:e2e:report` delegating to the package.
8. Produce terminal and HTML reports, traces retained on failure, and screenshots on failure. Initially omit video and XML reporters. Ignore generated reports and results; do not commit session state or credentials.

Acceptance: dependency installation is reproducible, type-checking passes, tests are discoverable, and origin validation fails clearly. The package starts or stops no application process.

## Phase 2: Fixtures and isolated data

The backend prerequisite can proceed independently of Phase 1. Authentication fixtures depend on Phase 1; data fixtures depend on the backend prerequisite too.

### Backend prerequisite

1. Add focused workspace HTTP regression tests using the existing PostgreSQL integration fixture and local test conventions. Prove the authorized create/list/get path, the creation response DTO and usable `Location`, and rejection for a different organization. Cover anonymous rejection as appropriate to the existing fixture.
2. In `AddStepWiseWorkspaces`, register the existing `WorkspaceCreateHandler` and `WorkspaceListHandler` through the established `IAuthorizationHandler` pattern.
3. In workspace create/list actions, pass `new OrgKey(orgId)` or the corresponding organization variable to authorization, matching the handlers and neighboring organization/runbook actions.
4. Return the declared `WorkspaceDto` from creation and correct action route values so its `Location` resolves to the created workspace. Verify versioned routing through the HTTP regression test.
5. Keep this correction limited to the existing workspace contract. Add no test-only endpoints or database reset mechanism.

### Fixture composition

1. Add an optional persona setting, defaulting to Developer for authenticated fixtures and allowing Administrator. A test requesting only the plain `page` or login page object must remain unauthenticated.
2. The authenticated-session fixture calls `GET /api/v1/auth`, discovers the requested persona, and posts `{ userId }` to `/api/v1/auth/dev-login` with the UI `Origin` header. Assert setup response status and expose the returned user/organization ID.
3. Use `context.request` or `page.request` so authentication cookies belong to the same browser context. Do not assume Playwright's separate built-in `request` fixture shares browser cookies. Include `x-sw-org-id` where the server expects organization context.
4. Keep API helpers small and typed. They should expose only operations needed by the suite, validate setup responses, and return resource IDs/DTOs. They should not depend on UI stores or wrap the entire generated application client.
5. Provision a uniquely named workspace and runbook per mutation-test attempt. Use UUID-based names, so repetitions and future retries cannot collide. Use the returned IDs throughout setup, navigation, assertions, and cleanup.
6. Register cleanup as soon as a record is created. Fixture teardown deletes the owned runbook even after an assertion failure; cleanup errors must remain visible. Never delete shared records or broadly reset the organization.
7. Workspace deletion is unavailable. Leave empty test workspaces to the disposable database lifecycle and document this limitation. Do not add a workspace deletion feature for the MVP.
8. Log in afresh for each test. Do not add stored authentication state until measured cost warrants it.

Acceptance: setup creates usable isolated records and reports unavailable development login clearly. Failed tests clean up their owned runbooks. No mutations affect persona profiles, organization settings, or the shared default workspace.

## Phase 3: Page objects and user journeys

Auth/admin tests depend on Phase 1 and the authentication fixture. Runbook tests additionally depend on Phase 2 data setup. These test groups can be developed independently once their prerequisites are available.

### Page objects and accessible controls

- `LoginPage`: navigation, development-persona selection, and visible sign-in. Expose useful locators for assertions; do not authenticate through an API inside a UI-login action.
- `RunbooksPage`: navigate to the owned record, locate its row, open its actions, and complete the rename dialog. Scope matching to the owned record rather than list counts or assumptions that the organization is empty.
- Instantiate page objects through fixtures. Introduce a shared account-menu object only if more than one test needs the interaction.
- Add an accessible name to the icon-only account button in [UserMenu](../../../ui/src/screens/shell/Header.tsx) and the icon-only runbook actions button in [RunbookItemMenu](../../../ui/src/components/widgets/RunbookList/RunbookItemMenu.tsx). Prefer names that also improve assistive-technology use.
- Prefer `getByRole` and `getByLabel`, scoped to rows/dialogs where needed. Use stable test IDs only if semantic locators genuinely cannot identify the control.

### Required tests

| Journey | Setup and actions | Required evidence |
| --- | --- | --- |
| Visible Developer login | Start unauthenticated; select Developer and sign in through the UI. | Authenticated application renders; reload preserves the session; a protected request succeeds. |
| Logout | Start authenticated; use the visible account menu and Logout action. | UI becomes signed out and a protected request from the same context returns 401. |
| Administrator access | Authenticate as Administrator; open `/admin/users`; filter the user list. | Users page renders and filtering changes the visible results, exercising Blazor interactivity. |
| Developer denial | Authenticate as Developer; navigate directly to an admin page. | Navigation response is 403 and protected admin content is unavailable. |
| Runbook rename persistence | API-provision workspace/runbook; open the owned record; rename through its UI dialog. | Specific update request succeeds; reload displays the new name; API GET confirms the same name. |

For rename, establish the response wait before clicking Save and match the HTTP method plus the owned runbook's URL. Assert success before reload. An optimistic label change or closed dialog is not persistence evidence.

Use retrying Playwright assertions and meaningful `test.step` boundaries. Do not use fixed sleeps, `networkidle`, forced clicks to bypass real interaction problems, application-store evaluation, or API interception on the normal path. Avoid global assertions on every console/network error that would incorrectly fail intentional 401/403 cases.

Acceptance: all five journeys pass independently, real UI actions drive the behavior under test, and persisted outcomes are verified beyond optimistic UI state.

## Phase 4: Verification and handoff

Depends on the preceding phases.

1. Follow the repository Aspire skills to start a fresh isolated stack for validation, or use an explicitly identified disposable stack. Use the selected AppHost path and `--non-interactive`, wait for server/UI readiness with Aspire, and discover the public UI endpoint from `aspire describe`. Do not guess ports or touch another checkout's running stack.
2. Ensure the server is Debug + Development with migrations and the real Ollama dependency ready. The suite itself remains attach-only. A person or agent running validation owns any stack it explicitly starts.
3. Run `pnpm test:e2e:typecheck` and `pnpm test:e2e` with the discovered `STEPWISE_UI_ORIGIN`.
4. Run every test independently, then repeat the complete suite three times without retries, for example by forwarding `--repeat-each=3`. Confirm fixture names and cleanup remain independent across repetitions.
5. Temporarily induce an assertion failure in the runbook test, verify the trace/screenshot and owned-runbook cleanup, and remove the deliberate failure before final validation.
6. Verify useful failures for missing/malformed origin, unreachable target, and missing development-login capability. No long generic timeout should obscure a configuration error.
7. Run the focused workspace integration regressions with `dotnet test -m:1`, then appropriate existing backend checks for the authorization changes. Run `pnpm --dir ui test:run` for the UI changes. Keep failures and unrelated pre-existing blockers explicit.
8. Confirm running the suite does not shut down or restart the attached stack. Clean up any validation-owned stack separately according to Aspire guidance; leave any pre-existing attached stack untouched.
9. Check the final diff and ignored artifacts. Update the work record's status, validation results, review findings, and retrospective with actual evidence. Do not mark implementation complete based only on test discovery or type-checking.

Document prerequisites, Chromium installation, Aspire startup/readiness/endpoint discovery, the origin and TLS settings, headless/UI/debug/report commands, data ownership, and empty-workspace cleanup. Include a fresh-checkout walkthrough.

## Critical files

Paths below are repository-relative; the current checkout is `/home/greg/projects/stepwise.worktrees/setup-stepwise-playwright-typescript`.

| File or area | Change |
| --- | --- |
| `StepWise.Playwright/package.json`, `tsconfig.json`, `playwright.config.ts` | New package, strict checking, attached-stack configuration, scripts and diagnostics. |
| `StepWise.Playwright/fixtures.ts`, `api.ts` | Test-scoped authentication/data/page-object composition and narrow HTTP helpers. |
| `StepWise.Playwright/pages/LoginPage.ts`, `pages/RunbooksPage.ts` | Small page objects for actual repeated interactions. |
| `StepWise.Playwright/tests/auth.spec.ts`, `admin.spec.ts`, `runbooks.spec.ts` | Five required journeys. |
| `StepWise.Playwright/README.md` | Durable package usage and extension guidance. |
| [package.json](../../../package.json), [pnpm-workspace.yaml](../../../pnpm-workspace.yaml), [pnpm-lock.yaml](../../../pnpm-lock.yaml) | Workspace inclusion, dependencies, and root scripts. |
| [.gitignore](../../../.gitignore), [README.md](../../../README.md) | Ignore generated diagnostics and link/document E2E entry points. |
| [WorkspacesFeature.cs](../../../server/src/Workspaces/WorkspacesFeature.cs), [Controller.cs](../../../server/src/Workspaces/Controller.cs) | Focused workspace authorization and response-contract corrections. |
| `test/src/Integration/Workspaces.test.cs` | HTTP regressions using the neighboring integration fixture. |
| [Header.tsx](../../../ui/src/screens/shell/Header.tsx), [RunbookItemMenu.tsx](../../../ui/src/components/widgets/RunbookList/RunbookItemMenu.tsx) | Accessible names for controls used by the journeys. |
| [Work README](./README.md), [retro.md](./retro.md) | Implementation progress, validation, review, lessons, and follow-ups. |

## Explicitly deferred

- GitHub Actions and changes to publishing workflows.
- Automatic Aspire startup/shutdown in the test package, custom launchers, and same-checkout concurrent managed runs.
- Parallel mutation tests, additional browsers, saved authentication state, and visual regression suites.
- UI runbook creation/workspace navigation fixes, publishing, collaborative editing, workflow execution, and search-specific journeys.
- Password registration/email flows, external identity providers, and Release/published-asset authentication coverage.
- Model substitutes, mocked server APIs, new test-only endpoints, and a general testing framework.

The initial suite proves Debug + Vite behavior with the real backend; it does not claim production packaging coverage. Any additional prerequisite discovered during implementation should be addressed narrowly and reported, rather than silently expanding into deferred work.

## Research and validation status

Planning inspected application startup, Aspire CLI 13.5.3 command help, authentication, workspace authorization/registration, runbook stores and rename UI, admin pages, proxy routes, pnpm setup, and existing tests. Source findings above have not yet been reproduced through runtime tests. No dependencies were installed and no app or browser tests were run during planning.

## Official Playwright references

- [Best practices](https://playwright.dev/docs/best-practices)
- [Fixtures](https://playwright.dev/docs/test-fixtures)
- [Page object models](https://playwright.dev/docs/pom)
- [API testing and browser-context cookie sharing](https://playwright.dev/docs/api-testing)
- [Authentication and account isolation](https://playwright.dev/docs/auth)
- [TypeScript checking](https://playwright.dev/docs/test-typescript)
