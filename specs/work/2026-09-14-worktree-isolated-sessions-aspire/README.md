# Worktree-isolated Aspire sessions and testing

Status: implementation complete; validation limitations recorded below  
Started: 2026-09-14  
Baseline: `1d3685853aebe60744f4eda5b2337c4b241e1688` (local `main`, brought into this worktree)  
Scope: preserve the main development environment while making isolated worktrees and integration tests independent and disposable.

## Outcome and agreed decisions

The main worktree keeps its familiar ports and PostgreSQL data. Isolated worktrees
use Aspire-assigned ports and disposable PostgreSQL containers. Starting a fresh
isolated environment migrates a fresh database and provisions development users.
Stopping that environment removes its database storage.

| Behavior | Main development run | Isolated worktree | Automated integration tests |
| --- | --- | --- | --- |
| Entry point | `aspire start` | `aspire start --isolated` | Test-owned fixture |
| Ports | Existing defaults | Assigned by Aspire | Assigned by Aspire |
| PostgreSQL container name | `stepwise_postgres` | Aspire-generated unique name | Unique per fixture/run |
| PostgreSQL lifetime | Persistent | Session | Session |
| Data volume | Preserve existing volume | No retained data volume | No retained data volume |
| Full environment restart | Retains data | Fresh database | Fresh database |
| Server/UI-only restart | Retains data | Retains running database | As required by the test |

Main defaults include PostgreSQL `5432`, server HTTPS `5000`, UI HTTPS `5001`,
smtp4dev HTTP `3000`, and the AppHost dashboard/telemetry ports in its launch
profiles. PostgreSQL's container-internal port remains `5432` in every mode.
The SMTP endpoint currently has no fixed host port; keep it dynamically assigned.

The mode is selected by the launch command, not by Git branch name. A linked
worktree must be launched with `--isolated`; a plain `aspire start` is not
automatically isolated merely because it runs in a worktree.

## Implementation results

- The AppHost reads `DcpPublisher:RandomizePorts`. Normal mode retains the exact
  `stepwise_postgres` name, proxyless port 5432 binding, persistent lifetime, and
  generated named data volume. Randomized mode uses Aspire proxying and generated
  resource names, with PostgreSQL 18's `/var/lib/postgresql` path on tmpfs so the
  image cannot create an anonymous Docker volume.
- The existing server integration collection now owns a PostgreSQL-only Aspire
  fixture. It supplies per-run credentials, waits for health, injects the resolved
  connection string before server service registration, runs real migrations, and
  disposes the web factory before its database.
- The one-time real-AppHost smoke suite ran two stacks concurrently, exercised the API
  through each Vite origin, verified independent database markers, development-admin
  login, `/admin`, and WebSocket transport forwarding, restarted server and UI,
  and confirmed a full replacement starts with fresh data.
- Vite still proxies the existing `/_framework`, `/admin`, `/api`, `/f/`, and `/hub`
  routes to Aspire service discovery. Its TLS options now read the ignored per-worktree
  PEM files instead of passing their path strings as certificate contents.
- CI no longer provisions a fixed PostgreSQL service. The test fixtures own database
  lifecycle; the retained tests do not start Vite or require a local PEM pair.

### Retained test scope

After validation, the user chose not to carry the full-AppHost orchestration suite
or its model assertions forward. They served as one-time acceptance checks for this
work; their results remain recorded below. The PostgreSQL fixture, existing HTTP tests,
and focused database-isolation test remain. Ongoing full-app integration feedback comes
from CI/CD and local development rather than a retained orchestration regression suite.
The temporary CI certificate-generation step was removed, and Vite reads local TLS
files only when serving, so production builds do not depend on development certificates.

### Explicitly outside scope

- Changing the development routing into a server-owned BFF. The browser enters
  through Vite, which proxies backend routes to ASP.NET Core. Production serves
  built UI assets from ASP.NET Core.
- Reimplementing Vite service discovery, already merged in PR #69.
- Retaining isolated-worktree data, adding a persistence opt-in, or introducing a
  VS Code session-deletion hook, global resource sweeper, or scheduled cleanup.
- Framework upgrades, unrelated UI build fixes, authentication redesign, and
  Storybook endpoint changes.

## Pre-implementation baseline and evidence

- [AppHost](../../../StepWise.AppHost/AppHost.cs) uses Aspire 13.5.3. PostgreSQL
  unconditionally sets `WithContainerName("stepwise_postgres")`, host port `5432`,
  `IsProxied = false`, `TargetHost = "0.0.0.0"`, `WithDataVolume()`, and persistent
  lifetime. These settings currently apply to isolated launches too.
- The server already receives the database through
  `WithReference(db, connectionName: "DefaultConnection")`; SMTP host and port
  also come from endpoint references. Preserve this wiring.
- The UI now has `.WithReference(server)`.
  [Vite configuration](../../../ui/vite.config.ts) reads
  `services__server__https__0`, falling back to `https://localhost:5000` for
  standalone development. All proxy routes share that target, including the
  WebSocket routes. Keep this behavior.
- Aspire's project integration reads Kestrel endpoint configuration and injects
  listening-URL overrides. `AddViteApp` supplies the allocated target port using
  `--port`. Fixed defaults in those files are not themselves evidence of a
  collision; verify actual allocated endpoints before adding custom overrides.
- [Application initialization](../../../server/src/Startup/ApplicationInitialization.cs)
  already orders startup, including migrations and development-user provisioning.
  Development users are available only in Debug + Development, not in the `Test`
  environment.
- [Existing integration fixture](../../../test/src/Integration/WebApplicationFactory.cs)
  runs the server in-process with `WebApplicationFactory`, selects `Test`, removes
  hosted services, permits registration, and substitutes mail. It does not own a
  database. Test settings currently target shared `stepwise_test` on localhost.
- [Database registration](../../../server/src/Data/DatabaseConfiguration.cs)
  applies `Data:DbHost`, `Data:DbUsername`, and `Data:DbPassword` over the connection
  string. Both server and test `appsettings.Test.json` define these overrides.
  Supplying a generated connection string alone is insufficient if these values
  remain effective.
- [CI](../../../.github/workflows/build.yaml) currently supplies PostgreSQL as a
  service on host port `5432` and runs `dotnet test StepWise.sln -m:1`.

Earlier work reports browser validation through randomized Aspire ports in the
[development-auth work record](../2026-09-13-dev-auth-review/README.md#review-and-current-validation).
That is supporting evidence, not validation of this isolation change. Research
for this plan inspected source and CLI documentation; it did not launch a stack.

## Implementation phases

### 1. Make PostgreSQL configuration respect isolation — complete

Primary file: `StepWise.AppHost/AppHost.cs`.

1. Read `DcpPublisher:RandomizePorts` from builder configuration after creating the
   builder. In 13.5.3, CLI `--isolated` sets this value and Aspire's testing builder
   defaults it to true. Verify the value is available when composing the model.
2. Keep one PostgreSQL resource declaration. Apply the custom container name,
   persistent lifetime, data volume, and explicit proxyless/bind-host settings
   only for normal runs. In isolated runs, use session lifetime, generated names,
   and normal Aspire proxy behavior; do not add a retained data mount.
3. The existing host port can remain the normal default: Aspire ignores a fixed
   public port when randomization and proxying are enabled. Do not randomize the
   PostgreSQL container-internal target port or implement a free-port allocator.
4. Preserve resource/database names and the main volume's generated identity.
   Keep PostgreSQL 18 and the existing `pgusername`/`pgpassword` parameter contract.
   Test fixtures must supply their own explicit parameter values rather than
   depend on a developer's user secrets.
5. Verify both startup modes and the resulting resource model. Keep new branching
   local to the differing resource settings; no custom Git/worktree registry.

Completion: the same AppHost model supports normal and isolated launches, with
no change to the main database's container name, volume, or data.

### 2. Prove disposable storage and cleanup — complete

Omitting `WithDataVolume()` is necessary but is not sufficient proof of cleanup:
the PostgreSQL image can declare an anonymous volume.

1. Capture the test environment's actual container IDs and mounted volume IDs
   after startup. Compare their lifecycle before and after shutdown using
   read-only container-runtime inspection; do not print credentials.
2. Stop the specific AppHost and check that its session containers, processes,
   and anonymous volumes are removed. Repeating startup/shutdown must not leave
   database volumes accumulating.
3. If default cleanup leaves anonymous volumes, resolve that in this phase using
   supported resource/runtime configuration for ephemeral PostgreSQL storage or
   targeted cleanup owned by the fixture/AppHost. Verify the PostgreSQL 18 data
   path before configuring a mount. Document the chosen mechanism and evidence.
   Do not claim completion based only on removing the named-volume declaration.
4. Test disposal after a failed assertion and a failed/partially completed startup.
   Use `finally`/async disposal in test fixtures. If abrupt process termination
   leaves resources, document the exact scoped recovery command and its limits.

Never use global Docker pruning or `aspire stop --all` for validation. Stop by
AppHost path and remove only resources owned by the validation run. Do not remove
the existing main database or its volume. `aspire stop --force` can remove
persistent resource instances, but is not a named-volume deletion mechanism.

### 3. Give existing integration tests their own database — complete

Primary files: `test/src/Integration/WebApplicationFactory.cs`,
`test/StepWise.Server.Test.csproj`, `Directory.Packages.props`, and the server/test
`appsettings.Test.json` files as needed.

1. Keep the existing HTTP tests and `WebApplicationFactory` behavior. Add an async
   collection fixture that owns disposable PostgreSQL through Aspire hosting/testing.
   This fixture needs PostgreSQL only; do not start an unused UI and second server
   for in-process HTTP tests. Keep any shared resource setup small and local.
2. Start and wait for database readiness before constructing/starting the factory.
   Resolve its connection string through Aspire and inject it into the test host
   before database service registration. Ensure the effective `Data:Db*` settings
   cannot overwrite the assigned endpoint or fixture credentials. Avoid global
   process-environment mutation, which would couple concurrent fixtures.
3. Share the database within the existing xUnit collection, but allocate a fresh
   PostgreSQL instance per collection fixture/test run. Two independent test
   processes must be able to run from the same checkout without sharing storage.
   Let startup execute the real migrations; do not replace EF Core with a mock or
   use `EnsureCreated()` to bypass migration coverage.
4. Dispose the web factory before tearing down PostgreSQL. Preserve existing test
   substitutions for hosted services, mail, and registration.
5. Add a focused behavioral check for independent fixture data and cleanup. Use
   `.test.cs` for new tests, xUnit, and repository assertion conventions.

Completion: existing integration tests pass without a prestarted database on
localhost:5432, on a machine that may already be running the main environment.

### 4. Validate the actual distributed app — performed with limitations

The following checks were planned for implementation. The temporary orchestration
suite was subsequently removed at the user's request. The validation record distinguishes
completed checks from SMTP ownership, protocol-handshake/circuit, and updated-main-runtime
gaps; this phase is not a requirement to retain those tests.

Add a small Aspire smoke fixture/suite using `Aspire.Hosting.Testing` at the
matching package version and referencing the real AppHost. Place it with the
integration tests unless project build constraints justify a separate test project.

- Start the full AppHost with randomized ports and explicit test credentials.
- Wait for resource health with timeouts, then resolve endpoints from Aspire.
  Do not hard-code URLs or assume two consecutive runs must choose different
  ports; simultaneously running instances must have non-conflicting ports.
- Exercise an API request through the UI origin and a database-backed operation.
  Use distinct data markers to demonstrate that each instance reaches its own
  backend/database, including when the normal server is available on port 5000.
- Validate development-user login and `/admin` through the discovered UI origin
  in Debug + Development. Preserve the existing same-origin authentication flow;
  do not enable development login in the `Test` or production environment.
- Verify a real WebSocket/Blazor interaction. A successful HTML response alone
  does not validate WebSocket forwarding.
- Browser checks may use available browser/Playwright tooling without adding an
  extensive browser-test platform. Use separate browser contexts per instance:
  cookies on the same hostname are not separated by port. Browser-session
  isolation is distinct from PostgreSQL and endpoint isolation.
- Include a server/UI-only restart retaining data, followed by a full isolated
  shutdown/restart producing a fresh database with provisioned development users.

For concurrency acceptance, run the updated main configuration alongside two
isolated worktree configurations. Each must use the proposed AppHost changes;
do not compare against an old checkout accidentally. If the user's main stack
is already running, inspect and reuse it where possible. Do not stop or replace
it just to arrange a test. Record any main-mode validation that cannot be done
without disrupting that environment.

### 5. Wire CI and document the supported commands — implementation complete; CI not run

- Update `.github/workflows/build.yaml` so the integration fixtures own their
  database lifecycle. Remove the fixed-port PostgreSQL service only once all
  dependent tests use the new fixture. Ensure Docker, .NET, pnpm, and any required
  Aspire tooling are available in CI. Keep unrelated publish steps unchanged.
- Ensure tests receive credentials/configuration without developer user secrets.
  Document local TLS certificate setup for full-stack/browser runs; account for
  the current worktree-relative certificate paths and installed UI dependencies.
- Document normal/isolated start, resource restart, endpoint discovery, scoped stop,
  unit tests, and integration tests. Explain that full isolated restarts reset data.
  Refresh only the relevant obsolete setup instructions in the root README.
- Keep this work record updated with phase status, validation, and review. Add
  `retro.md` for implementation lessons and suggested follow-ups when work completes.

## Commands and implementation guidance

Read the repository's `.agents/skills/aspire/SKILL.md` and relevant sub-skills before
operating the app. Consult `aspire docs search` and `aspire docs api search` for
unfamiliar APIs. Use `aspire start` for AppHost execution, `aspire wait` for
readiness, and resource-specific restart/rebuild commands for resource-only changes.

From the selected worktree, the intended workflow is:

```bash
aspire start --isolated --apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive
aspire wait server --non-interactive
aspire wait ui --non-interactive
aspire describe --format Json --non-interactive
aspire stop --apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive
```

Use the CLI's documented AppHost targeting options or unambiguous working-directory
scope for discovery/wait operations when several stacks are running. Normal startup
uses the same command without `--isolated`. At planning time the CLI is installed
at `/home/greg/.dotnet/tools/aspire` but was not on the shell PATH; resolve the tool
location before treating it as missing. Use pnpm for JavaScript packages and `-m:1`
for direct `dotnet` commands. The repo's existing SessionStart hook supplies an
MSBuild response file in linked worktrees; preserve that support.

Baseline test commands, to be refined with focused suite filters during implementation:

```bash
dotnet restore StepWise.sln -m:1
dotnet test StepWise.sln -m:1 --configuration Debug --no-restore
pnpm --dir ui test:run
```

## Acceptance checklist

- [x] Normal-mode source preserves existing defaults; the live main container and volume were untouched.
- [x] Two isolated current-AppHost instances ran alongside the existing main environment without collisions.
- [ ] Concurrency with the updated main AppHost running: not exercised to avoid disrupting the existing main environment.
- [x] Each isolated UI reached its own backend and database.
- [ ] Per-instance SMTP inbox ownership: registration succeeded, but inbox delivery isolation was not inspected.
- [x] New isolated databases migrate and provision development users successfully.
- [x] Server/UI restarts retain data; full isolated restarts discard it.
- [x] Normal isolated shutdown leaves no owned PostgreSQL container or data volume.
- [x] Repeated and failed test runs dispose their resources; recovery limitations are recorded.
- [x] Existing integration tests work without a shared localhost database.
- [x] Concurrent integration-test processes use independent databases.
- [x] Full-stack API, login, admin HTML, and WebSocket transport passed through discovered endpoints.
- [ ] Successful Blazor protocol handshake and circuit interaction: not proven by the removed smoke assertions.
- [x] CI configuration uses fixture-owned test databases and includes the appropriate suites.
- [ ] GitHub Actions execution: not performed; local checks are not validation of the hosted CI environment.
- [x] Changed-code checks pass; unrelated failures and unperformed checks are explicit.
- [x] Documentation covers commands, prerequisites, data reset, and scoped cleanup.

## Validation and review record

Validation used .NET 10.0.12, Aspire 13.5.3, Docker 29.8.0, Node 24.21.0, and pnpm.

- `dotnet restore StepWise.sln -m:1` passed.
- `dotnet build test/StepWise.Server.Test.csproj -m:1 --configuration Debug
  --no-restore` passed with no warnings or errors after the final test changes.
- Before removing the temporary orchestration suite,
  `dotnet test StepWise.sln -m:1 --configuration Debug --no-restore` passed 50
  tests with 3 existing skips.
- After removing that suite, the same solution test command passed 48 tests with
  3 existing skips (including all 5 retained integration tests). The rebuild emitted
  existing server nullable/obsolete API and generated-entrypoint warnings.
- Vite configuration checks confirmed production builds do not load TLS files,
  serve mode still loads the PEM pair, and all five proxy routes remain present.
  The 4 UI tests also passed again after this change.
- `pnpm --dir ui test:run` passed 4 tests in 4 files.
- Two independent `dotnet test` processes running `PostgresIsolationTests` at the
  same time both passed. Each process itself started two simultaneous databases and a
  fresh replacement.
- The final real-AppHost smoke passed in 1 minute 16 seconds. Two live isolated
  PostgreSQL containers used host ports 32843 and 32842 while the main database
  remained on 5432. Both isolated containers reported
  `HostConfig.Tmpfs={"/var/lib/postgresql":""}` and `Mounts=[]`.
- After every successful run and three intentionally observed failing smoke iterations,
  runtime inspection found no test PostgreSQL/SMTP containers. The Docker volume list
  returned to its three-entry baseline each time. No global prune or `aspire stop --all`
  was used.
- The already-running main container remained ID `0481796abc69`, named
  `stepwise_postgres`, bound to `0.0.0.0:5432`, and mounted to
  `stepwise.apphost-737a534135-postgres-data`. It was never stopped or replaced.
- The temporary model test verified that normal-mode code retains the main container
  name, volume mount target, persistent lifetime, proxyless binding, and port, while
  randomized mode omits them and adds a runtime-args callback. The actual tmpfs
  arguments were verified separately by Docker inspection, not by that assertion.

### External review disposition

The user supplied an independent written review identifying three P2 findings:

1. **Partial-start cleanup — fixed.** The shared test runner now awaits all starts
   inside `try/finally` and disposes every successfully completed start, even when a
   sibling start faults. A focused regression injects a sibling startup-task failure,
   allows the real PostgreSQL startup to finish, and verifies its endpoint rejects a
   fresh non-pooled connection after cleanup. This tests ownership of the successful
   sibling; it is not an injected failure inside Docker or Aspire's own startup code.
2. **Production TLS dependency — fixed before review delivery.** Vite loads PEM
   files only for `command === 'serve'`. A follow-up check simulated missing PEM
   reads: production configuration loaded without any certificate read, while serve
   configuration failed with the expected `ENOENT`. No certificate files were moved
   or removed, and CI no longer generates them.
3. **Weak SignalR handshake assertion — removed with the orchestration suite.**
   The old assertions proved transport reachability, not successful protocol negotiation
   or a working Blazor circuit. Historical claims and the acceptance checklist now say
   so; no replacement orchestration suite was added, per the user's retained-test scope.

The reviewer ran a model test against existing binaries, inspected source and diff
whitespace, and simulated missing certificate reads. They did not independently rerun
the full-stack/runtime checks. Earlier Docker and concurrency evidence remains the
implementation agent's manual validation.

Review-fix validation: a fresh build and run of
`dotnet test test/StepWise.Server.Test.csproj -m:1 --configuration Debug --no-restore`
passed all 6 tests. A separate focused run of the new partial-start regression passed
in 7 seconds. Docker events for that focused run recorded creation/start and subsequent
destruction of container `eafd3d58b890` (`test-postgres-jygyfdkp`). No test PostgreSQL
containers remained, the Docker volume inventory stayed at its three-entry baseline,
and main container `0481796abc69` retained its port binding and named volume.
`git diff --check` passed. The full solution and hosted CI were not rerun for this
test-only cleanup fix; the earlier solution results remain recorded above.

## Remaining gaps and recovery limits

- The existing main AppHost was intentionally not restarted, so validation did not
  exercise current normal-mode code against the user's live data. The model check did
  not assert the generated volume source or every normal endpoint. Source comparison
  and runtime inspection support preservation but are not a current-code main restart.
- Per-instance SMTP inbox delivery and a successful Blazor handshake/circuit were not
  verified. These remain explicit gaps in the one-time full-stack evidence.
- Docker cleanup/volume checks and concurrent independent test-process checks were
  manual observations, not retained automated assertions. Empty replacement databases
  alone prove fresh storage, not removal of earlier containers or volumes.
- GitHub Actions was not run. Local Node 24 validation does not validate CI's Node 20
  environment. The reviewer also flagged pre-existing `upload-artifact@v2` and
  `download-artifact@v3` usage as a GitHub.com workflow blocker; those unrelated workflow
  versions were not changed or independently exercised here.
- Existing server background services treat cancellation during resource stop as a
  failure, and Aspire consequently reports the stopped server as `Unknown` rather than
  `Exited`. The completed smoke run proved it could be started again and retain database
  data. Correcting those hosted-service shutdown paths is separate work.
- Earlier observed disposal/failure cleanup did not cover the successful-sibling leak
  found by review; that path now has a focused regression. These observations are not
  exhaustive failure coverage. Uncatchable process or machine termination can bypass async disposal.
  Recovery is limited to `aspire stop --apphost StepWise.AppHost/StepWise.AppHost.csproj
  --non-interactive` for the specific registered AppHost; if registry state is also
  lost, inspect the recorded resource/container IDs and remove only those exact session
  resources. Never use global Docker pruning or `aspire stop --all` for this workflow.

## References

- [Aspire isolated-mode guidance](https://aspire.dev/whats-new/aspire-13-2/#isolated-mode-for-parallel-development)
- [13.5.3 CLI isolated-mode implementation](https://github.com/microsoft/aspire/blob/v13.5.3/src/Aspire.Cli/Projects/DotNetAppHostProject.cs)
- [13.5.3 port allocation and proxy behavior](https://github.com/microsoft/aspire/blob/v13.5.3/src/Aspire.Hosting/Dcp/DcpExecutor.cs)
- [13.5.3 container naming](https://github.com/microsoft/aspire/blob/v13.5.3/src/Aspire.Hosting/Dcp/DcpNameGenerator.cs)
- [13.5.3 volume naming](https://github.com/microsoft/aspire/blob/v13.5.3/src/Aspire.Hosting/VolumeNameGenerator.cs)
- [Aspire testing overview](https://aspire.dev/testing/overview/)
- [Aspire resource lifetimes](https://aspire.dev/app-host/resource-lifetimes/)
- [Aspire stop and persistent-resource cleanup](https://aspire.dev/reference/cli/commands/aspire-stop/)
- [VS Code Stop hook semantics](https://code.visualstudio.com/docs/agents/reference/hooks-reference#stop): stopping agent execution does not indicate that the session has ended.
- [Merged Vite service discovery and development authentication, PR #69](https://github.com/stepwisehq/stepwise/pull/69)
