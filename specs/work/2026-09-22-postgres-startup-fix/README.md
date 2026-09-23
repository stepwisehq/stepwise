# PostgreSQL startup fix

Status: Implemented and validated. The main checkout still needs the change applied and its AppHost restarted.

## Scope and diagnosis

The main AppHost's PostgreSQL container exited with code 1 after switching to
`pgvector/pgvector:0.8.1-pg18-trixie`. Aspire 13.5.3 derives the data mount path
from the image tag. The pgvector extension version prefix makes `WithDataVolume`
choose `/var/lib/postgresql/data`, although PostgreSQL 18 requires the mount at
`/var/lib/postgresql`.

Read-only inspection confirmed the existing named volume contains an
`18/docker/PG_VERSION` file with version `18`. No database migration or volume
deletion is needed for this failure.

## Implementation

- [AppHost](../../../StepWise.AppHost/AppHost.cs) explicitly mounts the volume at
  `/var/lib/postgresql`, retaining Aspire's existing generated volume name.
- [Regression tests](../../../test/src/Integration/PostgresStorage.test.cs)
  check the actual AppHost model's persistent mount path, volume identity, and
  writable setting, plus absence of persistent mounts in isolated mode.
- Isolated startup retains its existing tmpfs configuration.

## Validation and review

- `dotnet test test/StepWise.Server.Test.csproj -m:1 --filter FullyQualifiedName~PostgresStorageTests --verbosity quiet`: 2 passed.
- Started this worktree with `aspire start --isolated --no-build --non-interactive`;
  `aspire wait server --timeout 60 --non-interactive` reported healthy.
- Started the pinned pgvector image with a disposable volume mounted at
  `/var/lib/postgresql`, enabled the vector extension, and inserted a marker.
  After a container restart, the marker and vector version `0.8.1` remained.
- Stopped the validation AppHost and removed the disposable test container/volume.
- Reviewed the change for preservation of the existing volume name and isolation
  behavior. The original main-checkout container and database were not modified.

See [retro](retro.md) for the testing gap that allowed this regression.
