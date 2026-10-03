# Workspace initialization and login-to-page-creation regression coverage

Status: Implementation complete; focused validation recorded below.

## Scope

Add permanent Playwright coverage for a Developer signing in through the UI, navigating
from the landing page to Knowledge, and creating either a document or a runbook.
The expanded authorized scope fixes workspace initialization at the routing boundary,
resolves the current organization's default workspace on authenticated landing, and
uses the active workspace for Knowledge navigation. No database migration, editor changes,
new service layer, or general routing framework.

## Implementation

- Added two parameterized journeys in
  [login-page-creation.spec.ts](../../../StepWise.Playwright/tests/login-page-creation.spec.ts).
- Start with a fresh unauthenticated browser context and capture the session from the
  UI login response. Do not use the API-authenticated session or owned-workspace fixtures.
- Click the Knowledge header button and derive the workspace from the resulting URL.
  Do not reload or navigate directly to a workspace before creation.
- Verify creation, editable content, publication, and content persistence after reload.
  Delete only the page created by the test, including after later assertion failures.
- Reuse the creation page object with organization/workspace IDs instead of requiring
  a preauthenticated owned-workspace fixture. Updated existing callers accordingly.

### Workspace initialization fix

- Synchronize organization, workspace, and screen in a layout effect on every route
  navigation. Keep POP-only page/execution loading in a separate effect, preserving
  a newly created page's Write mode on PUSH navigation.
- Resolve authenticated `/` through the existing workspace-list API and replace the
  landing history entry with the organization's actual default workspace route.
- Expose the existing entity's `IsDefault` through `WorkspaceDto`, the OpenAPI snapshot,
  and the generated client. Regenerate using the repository's AutoRest TypeScript
  6.0.14 options; preserve unrelated snapshot ordering and formatting.
- Knowledge and Activity navigation use the active workspace or resolve the current
  organization's default. Remove workspace ID 1 from these navigation paths.
- Clear active workspace/page/document/execution state when the organization changes.
  Discard default-workspace responses after organization changes and cancel landing
  redirects after route changes. Route synchronization must depend on route changes,
  so the old route cannot overwrite a newly selected organization.

## Validation

### Baseline before the application fix

- Playwright TypeScript check passed.
- Playwright lint passed with six existing warnings in the publication tests.
- Both journeys failed at creation against an isolated Aspire stack with semantic search
  disabled. Both browser traces show `No active workspace` and zero page-creation requests.
  Login, landing-page rendering, Knowledge navigation, and menu interaction succeeded.
- The existing direct-navigation runbook journey successfully created a page and published
  an empty release. It then failed on edited publication: the document version remained 0,
  consistent with the previously documented editor initialization race.
- The first clean local build lacked the embedded Prose bundle. Rebuilding the generated
  outputs and restarting the isolated stack removed that error; both creation failures
  reproduced without it. No application source was modified.
- The new journeys' downstream editing and persistence assertions cannot be reached until
  the creation regression is fixed.
- Targeted lint and TypeScript checks passed after final edits; `git diff --check` passed.
- Stopped the validation-owned Aspire stack after the browser run.

Browser command (with the environment set to the discovered Aspire UI origin):

```sh
pnpm --dir StepWise.Playwright exec playwright test tests/login-page-creation.spec.ts tests/pages.spec.ts --grep 'through Knowledge navigation|runbook page can'
```

### Validation after the application fix

- `dotnet build StepWise.AppHost/StepWise.AppHost.csproj -m:1 --no-restore` passed with
  existing warnings. The stack was stopped during the build.
- UI `tsc -b`, Playwright typecheck, and Playwright lint passed; lint still reports the
  six existing publication-test warnings. `git diff --check` passed.
- Started an isolated Aspire stack with a generated temporary PostgreSQL password,
  `pgusername=postgres`, and semantic search disabled. Waited for `server` and `ui`
  and discovered the public UI URL through Aspire. Used the explicit ephemeral TLS opt-in.
- Both original signed-out UI-login journeys passed creation, editable Write mode,
  content entry, publication, and content persistence after reload. They also passed
  after the disposable database's default changed from workspace 1 to workspace 2.
- An additional temporary browser check verified creation directly after landing,
  the API's default marker, Knowledge retaining active nondefault workspace 1,
  switching through the UI to a second organization with default workspace 3,
  clearing prior page state, switching back to default workspace 2, and POP state.
  The organization/default setup changed only the disposable validation database.
  The temporary script was not added to the repository.
- Final combined browser run: all three targeted journeys passed (both login journeys
  and the existing direct-navigation runbook creation/edit/publication journey).
  The previously observed editor persistence race did not reproduce in this run;
  it remains outside the implementation scope and was not changed.
- Existing login journeys, page-object changes, and publication assertions were preserved.
  No sleeps or editor-state injection were added.
- Stopped the validation-owned Aspire stack after testing.

### Review feedback: pending responses during organization switches

- Capture the organization once when loading an active page or execution. After each
  asynchronous lookup, reject the result if the current organization has changed.
  Execution page lookups also retain the original organization instead of reading
  the new organization after awaiting the execution.
- Added [WorkspaceCtx.spec.ts](../../../ui/src/stores/WorkspaceCtx.spec.ts) using the
  real organization, page, and workspace stores with controlled API responses.
  Tests cover normal page loading in Write mode, normal execution loading, and a
  switch while either the page lookup, execution lookup, or execution's page lookup
  is pending. Stale results must preserve the new workspace and cleared active state
  and must not trigger navigation.
- All five focused tests and UI TypeScript checking passed. Targeted lint passed with
  one existing unused-parameter warning in `workflowRefresh`; `git diff --check` passed.
  Running the same tests
  against a temporary copy without the stale-response guards produced exactly the
  three expected failures; the two normal-loading cases passed. Temporary copies
  were removed, and existing Playwright tests were preserved.

## Review

The tests intentionally exercise the application's default-workspace flow. Run them on
the disposable validation database. Existing focused tests continue to navigate directly
to their own workspaces. These journeys remain enabled so CI can catch regressions.

The separate known editor initialization race can also be exposed by the content
assertions after creation works; no sleeps or application-state injection hide it.
