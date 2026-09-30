# TypeScript Playwright for StepWise

Status: Complete.  
Started: 2026-09-29.  
Scope: local TypeScript Playwright Test foundation against an isolated Aspire stack.

## Implementation plan

The [MVP implementation plan](./plan.md) is authoritative and supersedes the broader initial exploration. The user selected a local E2E foundation and requested Playwright best practices, including fixtures and small page objects.

Deliverables:

- A `StepWise.Playwright` pnpm workspace package using Playwright Test and TypeScript.
- Attach-only application configuration, Chromium, one worker, and failure diagnostics.
- Test-scoped authentication and data fixtures, narrow API helpers, and small page objects.
- Focused workspace API corrections needed to provision isolated data.
- Five independent journeys: visible development login with reload persistence, logout, Administrator access, Developer denial, and runbook rename persistence.
- Local usage documentation and verified repeatability/cleanup.

CI, automatic stack management, publishing, collaboration, and additional browser projects are deferred. The full scope boundaries, repository evidence, file list, and acceptance checks are in the plan.

## Implemented

| Phase | Status | Result |
| --- | --- | --- |
| Package and configuration | Complete | Official `pnpm create playwright` scaffold adapted into an ESM package with strict TypeScript, Chromium-only attach configuration, root commands, reports, and origin/TLS validation |
| Workspace API prerequisite | Complete | Handler registration, `OrgKey` authorization resources, DTO response and resolvable `Location` |
| Authentication and data fixtures | Complete | Per-test browser sessions, persona selection, narrow API helper, UUID workspace/runbook setup, runbook teardown |
| Page objects and five journeys | Complete | Small login/runbook page objects and all agreed login, logout, admin, denial, and rename journeys |
| Runtime verification and documentation | Complete | Aspire-isolated validation, failure diagnostics/cleanup proof, package and root documentation |

The suite was initialized with `pnpm create playwright StepWise.Playwright --lang TypeScript
--browser chromium --no-examples --no-browsers --quiet`, then adapted to the agreed repository
constraints. It is named `@stepwisehq/playwright` and does not
contain a `webServer` or any application lifecycle code. The account button, runbook action
button, and login title now expose semantic accessible names/roles used by both assistive
technology and browser tests.

## Validation and review

The workspace regression was added before the fix. Its authorized round trip reproduced the
source hypothesis as `403 Forbidden`; anonymous and cross-organization rejection already
worked. After the focused server corrections:

- `WorkspaceControllerIntegrationTests`: 3 passed.
- Broader non-semantic server integration set: 17 passed.
- Existing UI Vitest suite: 6 files and 14 tests passed.
- `pnpm test:e2e:typecheck`: passed.
- Playwright discovery: exactly 5 tests in 3 files.
- After recreating the package with the official initializer, type-checking passed again and
  discovery still reported exactly 5 tests in 3 files on Playwright 1.63.0.
- Each of the five browser journeys passed independently.
- Final `--repeat-each=3` run: 15 passed in 29.8 seconds with one worker and zero retries.

The browser validation used an Aspire-owned isolated stack. Aspire reported the server and UI
healthy before testing, with Debug + Development, real PostgreSQL, and the real
`nomic-embed-text:v1.5` Ollama resource. After the repeated suite, Aspire still reported the
server, UI, database, and embedding model as Running/Healthy; the suite had not restarted or
stopped them. The validation-owned stack was then stopped separately.

Failure-path evidence:

- A deliberate runbook assertion failure produced a 52,504-byte screenshot and a
  988,608-byte retained trace.
- The failed attempt's owned runbook ID returned `404` afterward, proving fixture teardown ran.
- Missing origin, path-bearing malformed origin, unreachable target, and a real Production
  server with no development personas each failed with a targeted message.
- A cold-stack Blazor check exposed that prerendered content can appear before the interactive
  circuit accepts input. The admin journey now uses a bounded retrying interaction/assertion,
  with no fixed sleep.

Chromium 1.63.0 was installed. The validation host lacked Playwright's system libraries and
did not permit interactive sudo, so the run used non-privileged locally extracted copies of
the four libraries required by the headless binary. The durable setup guide documents the
normal `playwright install-deps chromium` machine prerequisite.

The agreed exclusions remain unchanged: no CI, automatic launcher, parallel mutation tests,
collaboration, publishing, or extra browsers. Workspace deletion remains unavailable, so the
mutation fixture leaves UUID-named empty workspaces in the disposable validation database and
deletes only its owned runbook. No remaining MVP implementation gap was found.

See [retro.md](./retro.md) for lessons and follow-ups.
