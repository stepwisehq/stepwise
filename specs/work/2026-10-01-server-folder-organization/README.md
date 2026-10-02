# Server folder organization

Status: complete  
Started: 2026-10-01

## Scope

Finish the server file consolidation identified by the organization review:

- Move orchestration service, HTTP controller, gRPC implementation, and run attachments into Orchestration.
- Move Quartz models into Scheduling and Kubernetes executor code into Runner.
- Place API helpers and error contracts under Api, the authentication cookie helper under Auth, and shared persistence models under Data.
- Preserve KeyValue, mail infrastructure, existing namespaces, routes, service lifetimes, and EF model identity.
- Remove redundant private fields that merely copy primary-constructor parameters in server services and controllers, along with newly exposed unused injections. Preserve meaningful derived values and computed accessors.

The user requested two GPT-6.1-sol workers, one for relocations and one for constructor cleanup. File moves and code-content edits have separate ownership; constructor edits to moved files use their destination paths.

## Phases

1. Review remaining legacy folders and references — complete.
2. Relocate files and update current documentation links — complete (16 files).
3. Simplify primary-constructor captures — complete (48 alias fields across 11 files; nine unused constructor parameters removed).
4. Review the combined diff and validate Debug tests, integration tests, and Release build — complete.

## Validation and review

- Server tests: `dotnet test server/StepWise.Server.csproj -m:1 --no-restore --verbosity quiet` — 75 passed, three existing skips, zero failures.
- Fourteen relocated files are byte-for-byte unchanged. The two remaining relocations contain the requested constructor cleanup.
- Constructor review found and fixed local-variable shadowing in mail creation, secret listing, and job checkout. Existing options snapshots and live user accessors remain intact.
- No schema, endpoint, namespace, or dependency-registration changes. Existing runtime scaffolding is retained rather than activated or removed.
- PostgreSQL/API integration tests: `dotnet test test/StepWise.Server.Test.csproj -m:1 --filter 'FullyQualifiedName!~SemanticIndexingTests' --verbosity quiet` — 117 passed, zero failures or skips. Semantic indexing tests requiring the separate embedding service were excluded; embedding behavior was not changed.
- Release build: `dotnet build server/StepWise.Server.csproj -c Release -m:1 --verbosity quiet` — succeeded with 17 existing warnings and zero errors. No unread-primary-constructor-parameter warnings remain.
- `git diff --check` passed. Current documentation links were updated; historical work records were preserved. Empty legacy directories were removed.
- Review covered relocation byte comparisons, constructor field replacements, local shadowing, direct constructor callers, and preservation of namespace/registration/model declarations. No external OAuth, SMTP, gRPC, or Kubernetes runtime integration was exercised.
