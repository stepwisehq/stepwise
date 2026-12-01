# Server feature conventions

Feature folders own their registration details; Program and the shared DbContext
explicitly compose them. These conventions apply to new and updated server code.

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
- Keep one shared context with centralized DbSets and migrations. Cross-feature
  relationships have one owner, normally the feature containing the dependent entity.
- Keep middleware ordering and startup dependencies visible in Program. Await plugin
  and database initialization before starting the host and its background services.
- Shared infrastructure can expose named configuration methods without pretending to
  be a product feature. Use hosted services and DI scopes for background work.
- When reorganizing existing code, preserve service lifetimes, routes, model identity,
  and startup behavior unless a behavior change is explicitly part of the work.

## Placement

Keep services, controllers, DTOs, models, and resource authorization handlers with
their feature. A feature README can explain responsibilities, dependencies, and
non-obvious behavior when the code alone is insufficient; it is not required.

MCP tools and their tests live in the owning feature's `Mcp/` directory. Shared
transport, options, and request-context infrastructure live in `StepWise.Server/src/Mcp/`.
Program explicitly registers feature tools with the SDK builder.

Repository-wide design specifications live in `/specs`. Phased work, validation,
and review history live in `specs/work/YYYY-MM-DD-short-name/README.md`, with lessons
and suggested follow-ups in a neighboring `retro.md`. Use the work's start date and
keep the path stable after completion. Mark completion in the README rather than
moving the directory to an archive.

The registration refactor's [work record](work/2026-09-13-server-feature-registration/README.md)
and [retrospective](work/2026-09-13-server-feature-registration/retro.md) explain the
migration and its tradeoffs.
