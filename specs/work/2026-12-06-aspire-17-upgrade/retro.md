# Retrospective

## Lessons

- Updating the CLI does not update AppHost packages; keep the central package versions aligned.
- The new path-based .NET resource removes the orchestration-only project reference while preserving ordinary application and test references.
- Keep the default launch-profile selection when migrating a registration that did not explicitly select a profile.

- Run CLI lifecycle operations after distributed tests finish: both discover AppHosts by the same project path, so a CLI start can stop test-owned instances even with isolated ports.

## Follow-ups

- Revisit Aspire watch support when it becomes available for `DotnetProjectResource` if that workflow is needed.
