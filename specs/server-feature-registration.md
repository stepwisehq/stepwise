# Server feature registration

## Status and scope

Phase 1 (Secrets, Orchestration, Runner) is accepted by the user.
Phase 2 (Documents and Runbooks) is implemented, validated, and independently reviewed
with no findings, pending user acceptance. Phases 3 and 4 are not authorized.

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
- Include all new feature files together with the old-path deletions in the eventual
  commit. User acceptance of Phase 2 remains pending.

## Future phases — Not authorized

### Phase 3 — Remaining features

Migrate Files, Organizations/Workspaces, Jobs, Auth, and Admin in reviewable slices.
Move resource authorization handlers with their owning features before final Auth
extraction. Preserve routes and authentication behavior.

### Phase 4 — Startup and infrastructure

Extract shared database, mail, data protection, and API configuration. Move startup
implementations to their owners while keeping execution order visible. Convert the
Runner monitor to a BackgroundService with shutdown and test-host validation.
Remove obsolete startup scaffolding.

Refine each future phase before implementation.
