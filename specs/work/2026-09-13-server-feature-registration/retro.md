# Server feature registration retrospective

Status: completed work; follow-ups below are suggestions, not authorized scope  
Work record: [Server feature registration](README.md)

## Assessment

The refactor improved ownership and discoverability with little new machinery.
Program now shows the application's features, request pipeline, and initialization
order. Features own the details behind those calls. This is a good fit for the
project's preference for locality, simple code, and framework conventions.

The design uses ordinary extension methods, explicit composition, one shared
DbContext, and optional feature hooks. It avoids reflection discovery, mandatory
interfaces, feature registries, and empty methods. The monitor's BackgroundService
and async DI scopes give the host responsibility for lifecycle and cleanup.

## What worked

- Small initial scope established the convention before broader file consolidation.
- Phase acceptance and independent written reviews kept scope and tradeoffs visible.
- Preserving namespaces, model identities, routes, and file contents made moves easy
  to verify and limited behavior changes.
- Validation expanded with risk: model and DI checks first, authentication/Admin HTTP
  checks next, then real PostgreSQL startup and monitor lifecycle checks.
- Removing inactive scaffolding made the resulting composition easier to read.

## Tradeoffs retained

Features still share a database and depend on one another. The folders provide
organizational ownership, not independent deployment boundaries. Central DbSets and
explicit registration lists remain useful; eliminating them alone would not justify
more abstraction. Some namespaces and Orchestration file locations remain historical.

Active task plugins cannot observe cancellation because ITask.Execute has no token.
Host shutdown waits for active work within its timeout. External OAuth, AWS key
persistence, packaged browser assets, and real plugin workloads were not exercised.

## Process improvements

Our strongest HTTP and database probes were external `/tmp` harnesses. They provided
useful evidence but are less durable than repository tests and sometimes manually
composed services rather than exercising production startup. Preserve selected
behavioral checks instead of growing tests that merely mirror registration code.

Phase 4 combined configuration extraction with a substantive monitor lifecycle
change. Future work should make those separate review units when possible.

Review prompts should name the accepted baseline, include untracked files, and
separate independently rerun checks from prior validation evidence. Let the user
select the review chat's subscription when the creation tool cannot select it.
Return concise command output directly so validation is visible in the chat.

## Suggested follow-ups

| Priority | Work | Reason |
| --- | --- | --- |
| First | Preserve selected HTTP/startup checks in repository tests | Cover authentication, Admin access, first-run initialization, and migration-disabled startup; prefer the production startup path where practical. |
| Next | Define task cancellation and interruption behavior | Decide what happens to claimed work and external side effects before introducing cancellation tokens. |
| Opportunistic | Finish Orchestration file consolidation | Registration is local, while its service, controllers, DTOs, and some models remain in older shared folders. |
| Opportunistic | Align namespaces as features are otherwise changed | Improve locality without a broad rename solely for symmetry. |
| When deployment work requires it | Exercise external integrations and packaged assets | Validate AWS persistence, OAuth, browser assets, and actual plugin workloads. |

The refactor itself is complete. These follow-ups should be scoped separately; they
do not constitute another required phase.
