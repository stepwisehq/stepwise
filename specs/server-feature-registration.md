# Server feature registration

## Status and scope

Phase 1 implementation is authorized: Secrets, Orchestration, and Runner only.
Phase 1 is implemented and validated, pending user review. Do not begin Phase 2 until the user
agrees that Phase 1 is complete and authorizes the next phase.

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
- User agreement that Phase 1 is complete remains pending.

## Future phases — Not authorized

### Phase 2 — Documents and Runbooks

Consolidate services, controllers, DTOs, models, and authorization handlers into
their feature folders. Extract service/model registration and document hub mapping.
Runbooks owns publication-to-snapshot configuration. Review Prose ownership before
moving its registration. Keep shared search rewrite infrastructure distinct from
Runbook-specific search mappings.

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
