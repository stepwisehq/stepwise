# Aspire 17 upgrade

Started: 2026-12-06
Status: Complete. Validated isolated app left running at the user’s request.

## Scope

Upgrade Aspire from 13.5.3 to 17.0.1 and migrate the existing project-based AppHost to the current .NET project resource model. Preserve resource names, configuration, dependencies, endpoints, launch-profile selection, and isolation behavior. Keep the existing .NET 11 target and application architecture.

## Implementation

- Centrally version Aspire hosting and testing packages at 17.0.1.
- Replace the obsolete AppHost SDK with `Microsoft.NET.Sdk`, explicit `IsAspireHost`, and `Aspire.Hosting.AppHost` / `Aspire.Hosting.Dotnet` references. The CLI bundle is now the package default.
- Register the server through `AddDotnetProject` using its actual project path and remove its orchestration-only project reference. Retain the test project's aliased AppHost reference.
- Update hosting tests to query `DotnetProjectResource`. The testing builder preserves the AppHost project directory independently of its temporary configuration content root.

## Validation

- `dotnet restore StepWise.sln -m:1`: passed.
- `dotnet test StepWise.Server.Tests/StepWise.Server.Tests.csproj -m:1 --filter FullyQualifiedName~AssistantHostingTests --no-restore`: 4 passed; existing unrelated compiler warnings remain.
- PostgreSQL storage/isolation/blob focused tests: 8 passed.
- Embedded server tests through `dotnet test StepWise.sln -m:1 --no-restore`: 237 passed, 3 existing skips.
- `dotnet test StepWise.Server.Tests/StepWise.Server.Tests.csproj -m:1 --no-build`: 166 passed, including semantic integration.
- `pnpm install --frozen-lockfile`: passed without lockfile changes.
- Final `aspire start --isolated --no-build` run with default Development semantic search settings: started successfully; `aspire wait` confirmed PostgreSQL, server, and UI healthy. The app remains running at the user’s request.
- Dashboard automatic opening was attempted by the coordinator; the host browser tool failed, so the dashboard is supplied as a clickable link in the final response.

An initial broad test attempt was invalidated by a concurrent CLI startup stopping the test-created AppHost. The complete integration suite was rerun sequentially and passed. All subsequent CLI startup was performed after test completion.

## Review

Independent GPT 6.1 Sol review completed with no findings; `git diff --check` passed.

## Workflow limitation

Aspire 17's new .NET project resource does not yet support the Aspire service/AppHost watcher or `aspire run --watch`. Existing start/restart workflows remain applicable. Deployment publishing was not requested and is not validated by this local upgrade.

## References

- `aspire docs get migrate-to-the-new-dotnetprojectresource --non-interactive`: official migration guide.
- [Aspire 17 release notes](https://aspire.dev/whats-new/aspire-17/)
