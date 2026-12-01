# Standardize project folder names

Status: Complete
Started: 2026-11-30

## Scope

Use `StepWise.<Name>` consistently for top-level application project folders and match .NET project filenames to their project names. Update build, workspace, orchestration, container, test, and current documentation references.

| Previous folder | Project folder | .NET project filename |
| --- | --- | --- |
| `server` | `StepWise.Server` | `StepWise.Server.csproj` |
| `core` | `StepWise.Core` | `StepWise.Core.csproj` |
| `runner` | `StepWise.Runner` | `StepWise.Runner.csproj` |
| `test` | `StepWise.Server.Tests` | `StepWise.Server.Tests.csproj` |
| `ui` | `StepWise.UI` | — |
| `prose` | `StepWise.Prose` | `StepWise.Prose.csproj` |

Existing `StepWise.AppHost`, `StepWise.ServiceDefaults`, and `StepWise.Playwright` project folders already follow the convention. npm package names, Aspire resource names, and internal feature/framework folder names retain their existing identities. The test assembly and namespaces now use `StepWise.Server.Tests`, with the friend assembly reference updated. Prose explicitly retains its `prose` assembly name and root namespace to preserve embedded resource identity. Historical work records remain unchanged.

## Phases

1. Rename project roots and mismatched project filenames.
2. Update active project, tooling, workspace, and documentation references.
3. Validate project resolution, frontend tooling, and remaining path references.

## Validation

- `dotnet build StepWise.sln -m:1 --verbosity quiet` passed with zero errors.
- `dotnet test StepWise.sln -m:1 --no-build --no-restore --filter 'FullyQualifiedName!~SemanticIndexingTests' --verbosity quiet` passed: 235 server tests passed with three skips, and 154 integration tests passed. Embedding-service tests were excluded.
- `dotnet publish StepWise.Server/StepWise.Server.csproj -m:1 --configuration Release --verbosity quiet` passed. Verified the published executable, frontend index, and renamed packaged documentation path.
- Frozen offline pnpm installation passed without dependency version changes.
- UI production build and 118 UI tests passed, with one skipped.
- Prose bundle build, Playwright lint, and Playwright typecheck passed; lint reported eight warnings.
- Build warnings include existing compiler/analyzer, NuGet advisory, dependency bundle, and sourcemap warnings; dependency versions were unchanged.
- Whitespace checks passed with `git -c core.whitespace=cr-at-eol diff --check` to account for existing CRLF files.
- Full browser end-to-end tests and Docker image smoke tests were not run.

## Review

Three GPT-6.1 Sol agents handled .NET references, frontend tooling, and documentation, with a separate final path review. Review caught and corrected segmented packaged-document paths, stale nested editor configurations, an accidental external documentation URL substitution, and an empty solution folder that duplicated the server project name.

Directory and project-file moves used `git mv`. Current documentation describes the project-root convention; historical work records are unchanged. CI, Docker, workspace configuration, and editor paths now use the new roots.
