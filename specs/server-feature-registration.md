# Server feature registration

## Status and scope

Phase 1 (Secrets, Orchestration, Runner) is accepted by the user.
Phase 2 (Documents and Runbooks) is accepted after an independent review with no
findings. Phase 3 is accepted after independent review with no findings.
Phase 4 is implemented, validated, and independently reviewed with no findings.
All four phases have completed written review. Final user acceptance remains pending.

## Convention

- Each feature exposes a static `<Feature>Feature` class in `<Feature>Feature.cs`.
- `AddStepWise{Feature}(IServiceCollection, ...)` owns services, options, validators,
  authorization handlers, and hosted-service registrations as applicable.
- `Configure{Feature}(ModelBuilder)` owns feature model configuration and returns
  the builder. Substantial mappings can be delegated to `ModelConfiguration.cs`.
- `Map{Feature}(IEndpointRouteBuilder)` owns explicit endpoint mappings when needed.
  Controllers continue to use framework discovery.
- `Use{Feature}(IApplicationBuilder)` is available for feature middleware when needed.
- Implement only necessary entry points; no empty hooks, feature interfaces,
  discovery, or aggregate registration framework.
- Composition stays explicit in `Program.cs` and `StepWiseDbContext`. Features do
  not implicitly register other product features. Pass configuration or environment
  information only where needed.
- Keep one shared context, centralized DbSets and migrations, and existing namespaces
  during Phase 1. Preserve lifetimes, routes, middleware order, and startup behavior.

## Phase 1 — Establish the convention

- Secrets: consolidate `SecretService` registration and existing model mappings in
  `SecretsFeature.cs`.
- Orchestration: consolidate `OrchestrationService` and workflow validator registration
  in `OrchestrationFeature.cs`; expose `ConfigureOrchestration()` and delegate the
  existing mappings to `ModelConfiguration.cs`.
- Orchestration owns `MapOrchestrationEnums()`. The shared `MapStepWiseEnums()`
  delegates to it, preserving the hosting and LINQPad configuration paths.
- Runner: replace `AddRunner()` with `AddStepWiseRunner()` in `RunnerFeature.cs`.
  Preserve service lifetimes, queue capacity, and manual monitor startup.

No controller/service/model relocation, broad namespace cleanup, Auth extraction,
monitor lifecycle conversion, middleware changes, or database schema changes.

Completion checks:

- No individual service registrations for these three features remain in Program.
- Feature model and provider mapping details live in their feature folders.
- Relevant tests pass and service resolution retains existing lifetimes.
- The model has no pending changes requiring a migration.
- The user reviews the result and agrees Phase 1 is complete.

Validation recorded on 2026-09-13:

- `dotnet test server/StepWise.Server.csproj -m:1 --filter 'FullyQualifiedName~StepWise.Orchestration' --verbosity minimal`:
  23 passed, 1 existing skipped test, 0 failed. Build succeeded with warnings in existing code.
- An isolated console harness outside the repository composed the three feature
  entry points with their shared dependencies and enabled DI scope/build validation.
  Services resolved; Secrets, Orchestration, and its validator retained scoped
  lifetimes; the monitor and queue retained singleton lifetimes; the queued hosted
  service used the same queue instance.
- The same harness constructed the actual pooled PostgreSQL context using
  `MapStepWiseEnums()` and checked `Database.HasPendingModelChanges()`: false.
  This did not connect to a database or start background workers.
- `git diff --check` passed. No live application or database integration run was performed.
- The user accepted Phase 1 and authorized Phase 2 after the separate written review.

## Phase 2 — Documents and Runbooks

Consolidate services, controllers, DTOs, models, and authorization handlers into
their feature folders. Extract service/model registration and document hub mapping.
Runbooks owns publication-to-snapshot configuration. Review Prose ownership before
moving its registration. Keep shared search rewrite infrastructure distinct from
Runbook-specific search mappings.

Phase 2 implementation decisions:

- Use `Documents/DocumentsFeature.cs` and `Runbooks/RunbooksFeature.cs`.
- Move each feature's service, controller, DTOs, models, and authorization handlers
  together; Documents also owns `DocHub.cs`. Keep existing type names and namespaces
  to preserve controller discovery, route names, and EF entity identity.
- Documents owns Prose options and singleton registration: its service and hub are
  the direct consumers. Keep the existing `./lib/schemas` path.
- Shared SignalR registration stays in Program; `MapDocuments()` maps `/hub/doc`.
- Move existing mappings without changing their values. Runbooks owns publication
  foreign keys/indexes and RunbookFts configuration; shared FtsRewrite mappings and
  database extension declarations remain central.
- Keep DbSets, migrations, shared authorization infrastructure, other feature files,
  startup ordering, and worker lifecycle unchanged.
- Validate the server tests, DI lifetimes, authorization registration, controller
  discovery, document hub mapping, and absence of pending EF model changes.

Phase 2 validation:

- Server test suite: `dotnet test server/StepWise.Server.csproj -m:1 --no-restore --verbosity quiet -p:WarningLevel=0`
  passed with 23 tests passed, 3 skipped, and 0 failures.
- An isolated harness at `/tmp/stepwise-phase2-verification` resolved the real
  Documents and Runbooks services with DI build/scope validation, verified their
  scoped lifetimes, the Prose singleton and schema loading, and all six singleton
  authorization handlers. Matching-organization authorization passed and
  mismatched-organization authorization was denied for sampled operations.
- The harness verified discovery of both controllers and authorization metadata on
  `/hub/doc` and `/hub/doc/negotiate`. All 11 relocated files are byte-for-byte
  unchanged from the Phase 1 baseline, including routes and authorization logic.
- The actual PostgreSQL EF context reports no pending model changes.
- `git diff --check` passed. No live database or HTTP integration run was performed.
- The fresh written review, supplied by the user, reported no findings after reviewing
  all tracked changes and all 13 new feature files. The reviewer independently reran
  the server tests and verification harness with the same passing results.
- Review limitations: no live PostgreSQL or HTTP/SignalR integration run; the harness
  is external and is not a committed regression test. Prose schema loading requires
  the existing server working directory; this relative-path behavior is unchanged.
- The user accepted Phase 2 and authorized Phase 3. Accepted Phase 2 baseline:
  `acc3cf85b180dff69c17855f897e4ab6751cf598`.

## Phase 3 — Remaining features

Migrate Files, Organizations/Workspaces, Jobs, Auth, and Admin in reviewable slices.
Move resource authorization handlers with their owning features before final Auth
extraction. Preserve routes and authentication behavior.

Phase 3 concrete ownership:

- Files: file controller/DTOs, blob and attachment models, FileSystem, PgBlobStorage,
  and the three existing file authorization handlers.
- Organizations: organization controller/DTOs, service, OrgAccessor, existing org
  authorization handler, UserOrgMembership model and membership mapping, and
  `UseOrganizationContext()` at the original middleware position. The shared
  Organization entity stays in `core`.
- Workspaces: controller/DTOs, Workspace model, existing authorization handler.
- Jobs: JobService, Job model, existing authorization handler. Quartz and runner
  lifecycle changes remain out of scope.
- Auth: auth and users controllers/DTOs, AuthService, ApplicationUser, user accessor,
  auth options, claims types/factory, authentication handlers, Identity registration
  and table mappings, JWT/anonymous/conditional Google schemes, application-cookie
  events, registration validator, and the existing MVC authenticated-user policy
  excluding the StepWise.Anonymous scheme.
- Admin: Razor/MudBlazor service registration and the existing `/admin` branch in
  `UseAdmin()`. Middleware order, Razor namespaces, and SysAdmin protection stay intact.
- Preserve existing namespaces and type names. UserOrgMembership and auth option
  records move to their owners without changing their declarations. No new resource
  handlers are enabled; only previously registered handlers move to each feature.
- No empty model/mapping hooks for features whose model attributes already suffice.
  Shared DbSets, migrations, database setup, mail transport, startup initialization,
  and legacy inactive seed helpers remain central for the future infrastructure phase.

Phase 3 validation:

- `dotnet test server/StepWise.Server.csproj -m:1 --no-restore --verbosity quiet -p:WarningLevel=0`:
  23 passed, 3 skipped, 0 failed.
- External verification project: `/tmp/stepwise-phase3-verification/Verification.csproj`.
  Run from the `server` directory with
  `dotnet run --project /tmp/stepwise-phase3-verification/Verification.csproj -m:1 --no-restore --verbosity quiet -p:WarningLevel=0`.
- The harness uses TestServer and the actual feature registrations, with DI build
  and scope validation, real Identity stores, and ephemeral data-protection keys.
  It passes with Google both configured and absent.
- Verified service lifetimes, user/org accessor aliases, request ClaimsPrincipal,
  the six relocated resource handlers' singleton lifetimes, controller discovery,
  Google scheme/callback configuration, and no pending EF model changes.
- Verified MVC policy acceptance of authenticated users and rejection of unauthenticated
  users and the StepWise.Anonymous scheme. HTTP checks cover application/anonymous
  401/403 responses without redirects, the AllowAnonymous auth endpoint, organization
  context for valid/invalid/missing headers, application/client cookies on sign-in
  and sign-out, and Bearer forwarding even when an application cookie is present.
- Admin HTTP checks: anonymous access returns 401, a non-admin user gets 403, and
  a SysAdmin can render `/admin/` successfully. Razor code and branch ordering are unchanged.
- 27 relocated files are byte-for-byte identical to the accepted baseline. Splitting
  ApplicationUser/UserOrgMembership preserved their declarations. `git diff --check` passes.
- Limitations: no live PostgreSQL operations, external Google authentication, browser
  asset verification, or runner background execution. The external harness is not a
  committed regression test and requires the existing server working directory.
- The completed written review supplied by the user reported no findings after
  reviewing all tracked changes and 36 untracked files against the accepted Phase 2
  baseline. The reviewer independently confirmed the 27 identical relocations,
  feature composition, DI/authentication behavior, middleware order, routes, and EF
  mappings, and reran the server tests and harness with the same passing results.
- Additional review limitations: the three infrastructure tests remain skipped;
  the external harness manually composes the actual feature registrations rather
  than running production startup.
- The user accepted Phase 3 and authorized Phase 4. Accepted Phase 3 baseline:
  `1be5c36ec724cb2d2aa2d0e979a0e397df87c296`.

## Phase 4 — Startup and infrastructure

Extract shared database, mail, data protection, and API configuration. Move startup
implementations to their owners while keeping execution order visible. Convert the
Runner monitor to a BackgroundService with shutdown and test-host validation.
Remove obsolete startup scaffolding.

Phase 4 concrete ownership:

- `Api/ApiConfiguration.cs`: MVC/JSON defaults, validation naming convention, API
  versioning/explorer, SignalR/gRPC, link generation, forwarding/CORS options, and
  Swagger registration/UI configuration.
- `Data/DatabaseConfiguration.cs`: pooled PostgreSQL registration with the existing
  override/interceptor/enum/history-table settings; migration/type reload, conditional
  first-run initialization, and connection warmup.
- `Data/DatabaseInitializer.cs`: first-run marker and transaction. `Search/SearchFeature.cs`
  owns search rewrite model mappings and seed SQL; seed values and model stay unchanged.
- `Services/Mail/MailConfiguration.cs` owns mail options and transient transport
  registration; `Startup/DataProtection.cs` owns the unchanged EF/AWS key-storage choice.
- `Plugins/PluginInitialization.cs` owns plugin loading through the existing core
  plugin loader. Program explicitly awaits plugins, then database initialization,
  before `RunAsync()` starts hosted workers.
- `Runner/MonitorLoop.cs` is a BackgroundService, registered using the existing
  singleton instance. It skips polling in the Test environment; removing hosted
  services in the integration test factory also removes the monitor.
- Polling delay is cancellable. Each task owns an async DI scope; plugins are created
  through that scope instead of the root provider. Processing failures are logged
  with the exception and retried on the next poll. Host shutdown waits for active
  processing up to its shutdown timeout. Plugin Execute has no cancellation contract,
  so active plugins cannot be forcibly cancelled by this refactor.
- Remove unused startup scaffolding, inactive seed/naming helpers, and commented-out
  startup alternatives. Keep middleware order and development-only endpoint behavior.
- No deployments, frontend changes, task-plugin API redesign, or schema migrations.

Phase 4 validation:

- `dotnet test server/StepWise.Server.csproj -m:1 --no-restore --verbosity quiet -p:WarningLevel=0`:
  27 passed, 3 existing infrastructure skips, 0 failed. Four new adjacent monitor tests
  cover cancellation while polling, scope disposal on failure, waiting for active
  scope disposal, and hosted registration/Test-environment suppression.
- `dotnet build server/StepWise.Server.csproj -c Release -m:1 --verbosity quiet -p:WarningLevel=0` passed.
- All four tests in `test/StepWise.Server.Test.csproj` passed against a newly created,
  isolated PostgreSQL 18 database through production Program startup. The run used
  `SW_ConnectionStrings__DefaultConnection` and matching `SW_Data__DbHost`,
  `SW_Data__DbUsername`, `SW_Data__DbPassword`, and `SW_Data__AutoMigrate=true` overrides.
  Migration history contains one migration, first-run marker is true, and search
  rewrites contain eight rows.
- `/tmp/stepwise-phase4-verification/Verification.csproj` uses the extracted API,
  database, data-protection, and mail registrations and passes the prior DI/auth/cookie/
  organization/Admin HTTP checks with Google configured and absent. Run from `server`
  using `dotnet run --project /tmp/stepwise-phase4-verification/Verification.csproj -m:1 --no-restore --verbosity quiet -p:WarningLevel=0`.
  This assumes Debug assets are restored. After a Release restore/build, first run
  `dotnet restore /tmp/stepwise-phase4-verification/Verification.csproj -m:1 -p:Configuration=Debug`.
- Its optional live database probes (set `STEPWISE_VALIDATION_CONNECTION`) verified
  plugin loading, repeat initialization/seed stability, no pending EF model changes,
  and AutoMigrate=false connection warmup without creating tables in a fresh database.
  The probes expect a separate empty database named `stepwise_phase4_warmup` on the
  same server. Both databases were isolated validation data.
- A Release binary ran in Production against the isolated database with no queued
  jobs. Logs showed plugin loading/database warmup before hosted monitor startup;
  polling ran and Ctrl+C produced the monitor exit log and process exit code 0.
- `git diff --check` passed. The validation server process was stopped and the
  disposable PostgreSQL container removed after testing.
- Limits: no external Google OAuth, AWS SSM persistence, browser/static-asset checks,
  or real task-plugin workload execution. Static assets were absent from the build
  workspace. Active plugins still have no cancellation API; host shutdown waits up
  to its timeout. The external HTTP/database harness is not committed, while the
  monitor lifecycle tests live alongside the monitor in the repository.

Phase 4 independent review supplied by the user:

- No findings after reviewing every tracked change and all nine untracked files
  against accepted Phase 3 commit `1be5c36ec724cb2d2aa2d0e979a0e397df87c296`.
- Independently confirmed configuration preservation, explicit startup ordering,
  database initialization semantics, middleware/authentication/model preservation,
  identical search-file relocations, and hosted monitor lifecycle/scope ownership.
- Reran server tests (27 passed, 3 skipped), the external HTTP harness with Google
  absent/configured after restoring Debug assets, the Release build, and diff checks;
  all passed.
- The reviewer did not rerun the four production-startup integration tests, live
  PostgreSQL probes, or Release monitor Ctrl+C probe because the disposable service
  had been removed. Those results remain implementation-stage validation evidence.
- The external TestServer harness does not exercise live database or runner work
  unless separately configured for its database probes. External OAuth, AWS SSM,
  browser/static assets, and real task-plugin execution remain unverified.

Final user acceptance remains pending. No further implementation phase is planned.
