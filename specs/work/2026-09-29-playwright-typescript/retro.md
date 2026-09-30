# Implementation retrospective

Existing Aspire isolation and development-cookie login provide most of the application infrastructure required by browser tests. The agreed MVP adds a small Playwright package with test-scoped fixtures, focused page objects, and test-owned data. Application lifecycle automation is deferred.

Repository inspection clarified constraints that generic setup advice would miss:

- The main UI is React/Vite, with Blazor administration.
- The server waits for an embedding model even during authentication tests.
- Development personas share an organization, so fresh browser contexts must be paired with owned mutable data.
- Workspace setup needs focused authorization registration/resource and creation-response corrections before fixtures can depend on it.
- UI runbook creation hard-codes workspace 1; the first persistence journey therefore creates prerequisites through APIs and renames through the UI.
- The rename dialog closes before saving completes, so persistence assertions must wait for the specific successful update and verify after reload.

Implementation confirmed the workspace source findings through HTTP before changing the server:
the user's organization could not create a workspace because the specialized handlers were not
registered and the controller authorized an integer rather than `OrgKey`. The focused regression
also caught the response contract and route-value requirements in one readable round trip.

Playwright's native fixtures fit the ownership model cleanly. Authentication cookies stayed in
each browser context, data setup used the same context request client, and teardown remained
active after a deliberate assertion failure. UUID names prevented collisions across three suite
repetitions. The unavailable workspace-delete contract is acceptable for an isolated disposable
database and was better documented than expanded.

The package should start from the framework's supported initializer even when most generated
defaults need tailoring. After review, it was recreated with `pnpm create playwright`, selecting
TypeScript and Chromium while declining examples, browser download, and CI. The attach-only
configuration and existing journeys were then reapplied over that generated baseline. Starting
from the conventional scaffold makes dependency setup and project provenance easier to audit;
an exact desired end state was not a good reason to hand-author the initial package.

Runtime work produced several repository-specific lessons:

- The login title looked like a heading but was a `div`; making it `h1` improved the product and
  enabled a semantic locator.
- React Aria exposes items in the runbook `treegrid` as rows, not treeitems. The accessibility
  snapshot was the reliable source for the page-object locator.
- Blazor prerendering can expose the users table before the interactive circuit handles input.
  A bounded retrying action/assertion is stable on a cold stack without adding sleeps.
- An Aspire resource rebuild retains environment values captured by the running AppHost model.
  Verifying missing development login required a separately restarted Production stack, after
  which Development was restored and validated again.
- The suite left every attached resource running; lifecycle ownership stayed outside Playwright.

Suggested follow-ups remain the explicitly deferred work rather than MVP gaps: CI, additional
browsers, automatic stack management, parallel mutation coverage, and broader journeys. If a
workspace delete contract is added for product reasons later, the fixture can clean up the empty
workspace as well. Stored authentication should be considered only if measured runtime cost makes
fresh per-test login materially expensive.
