# UUIDv7 Entity IDs

- **Started:** 2026-09-29
- **Status:** Completed 2026-10-01.

Move newly created persisted entity primary keys from UUIDv4 to UUIDv7 using `Guid.CreateVersion7()`. Keep existing UUIDv4 rows intact, continue relying on Npgsql for convention-generated keys, and leave security tokens, leases, transient identifiers, DTO/spec IDs, and document-node IDs unchanged.

## Findings

- The server targets .NET 10 and uses Npgsql Entity Framework Core 10.0.3.
- Npgsql 10.0.3 already calls `Guid.CreateVersion7()` for `Guid` properties generated on add without a SQL default.
- Convention-generated IDs such as `ApplicationUser`, `IdentityRole<Guid>`, `RunbookPublication`, `RunbookRun`, `Input`, and `RunData` therefore already use UUIDv7.
- Explicit entity initializers and manual assignments using `Guid.NewGuid()` bypass that provider behavior and are the remaining UUIDv4 sources.
- PostgreSQL stores both versions in the same `uuid` type. There are no database-side UUID defaults, so no schema or data migration is needed.

## Decisions

- Migrate only IDs for EF-persisted entities and the application creation paths needed to establish their relationships.
- Use the platform API directly; do not add an ID service, helper, custom EF generator, or database UUID function.
- Keep IDs generated in the entity initializer when callers do not need to coordinate the value.
- Keep explicit local generation where the value is needed before tracking, such as Blob storage keys, orchestration Step construction, and SemanticEmbedding child foreign keys.
- Make attachment ID generation entity-owned and remove redundant controller/service assignments.
- Do not rewrite existing UUIDv4 keys. Re-keying would touch foreign keys, URLs, and external references without product benefit.
- Continue using timestamps for chronology. UUIDv7 IDs must not become an ordering or pagination contract.
- Add no UUID-specific tests. Testing `Guid.CreateVersion7()` or Npgsql's value generator would duplicate platform/provider coverage rather than protect product behavior.

## Scope

### Included

- Entity-owned IDs for documents, runbooks, ranking containers, jobs, attachments, workflows, runs, steps, semantic embeddings, and secrets.
- Manual creation of Blob, Step, Attachment, and SemanticEmbedding IDs.
- The integration fixture that directly creates a persisted SemanticEmbedding ID.
- Existing build, test, persistence-flow, source-audit, and EF model-change validation.

### Excluded

- Job reservation values and other lease or security tokens.
- Identity security/concurrency values and fixed development persona IDs.
- Docker/container names and test-only uniqueness values.
- Workflow/spec/document-node IDs, including the UI's UUIDv4 workflow-definition identifiers.
- DTO defaults and non-EF runtime objects such as `Connection` and `WorkflowTask`.
- Database defaults, migrations, model snapshot changes, compiled-model regeneration, or existing-row backfills.

## Implementation

### Phase A: Entity-owned generation

1. Replace persisted entity `Guid.NewGuid()` initializers with `Guid.CreateVersion7()` in:
   - [Doc.cs](../../../server/src/Documents/Doc.cs)
   - [Runbook.cs](../../../server/src/Runbooks/Runbook.cs)
   - [Rank.cs](../../../server/src/Models/Rank.cs)
   - [Job.cs](../../../server/src/Jobs/Job.cs)
   - [Workflow.cs](../../../server/src/Orchestration/Models/Workflow.cs)
   - [Run.cs](../../../server/src/Orchestration/Run/Run.cs)
   - [Step.cs](../../../server/src/Orchestration/Run/Step.cs)
   - [SemanticEmbedding.cs](../../../server/src/Search/SemanticEmbedding.cs)
   - [Secret.cs](../../../server/src/Secrets/Secret.cs)

2. In [Blob.cs](../../../server/src/Files/Blob.cs), make `Attachment.Id` a non-required entity-owned UUIDv7 default while retaining `DatabaseGeneratedOption.None`.

3. Remove the now-redundant attachment ID assignments from [Documents/Controller.cs](../../../server/src/Documents/Controller.cs) and [OrchestrationService.cs](../../../server/src/Services/Orchestration/OrchestrationService.cs).

### Phase B: IDs needed before tracking

4. Replace the explicit Blob ID in [FileSystem.SaveAsync](../../../server/src/Files/FileSystem.cs) with UUIDv7. Preserve the local variable because PostgreSQL large-object storage needs the ID after the entity save.

5. Replace the Task, Pass, and Input Step IDs created by [BuilderExtensions](../../../server/src/Orchestration/Run/Builder.cs) with UUIDv7. Workflow, Run, and Step remain application-generated because [ModelConfiguration.cs](../../../server/src/Orchestration/ModelConfiguration.cs) configures them with `ValueGeneratedNever`.

6. Replace the SemanticEmbedding ID in [RunbookService.IndexRunbook](../../../server/src/Runbooks/RunbookService.cs) with UUIDv7. Preserve the local value because it is copied into the child chunk foreign keys before tracking.

7. Update the direct persisted SemanticEmbedding fixture ID in [SemanticIndexing.test.cs](../../../test/src/Integration/SemanticIndexing.test.cs) to UUIDv7 without adding new assertions or test cases.

### Phase C: Audit and documentation

8. Audit every remaining `Guid.NewGuid()` occurrence. Confirm each is an intentional non-entity identifier, an excluded document/spec identifier, or test-only uniqueness data.

9. Confirm [StepWiseDbContextModelSnapshot.cs](../../../server/src/Data/StepWiseDbContextModelSnapshot.cs) and [Data/Migrations](../../../server/src/Data/Migrations) remain unchanged. Do not commit an empty migration.

10. During implementation, update this record with the final status and validation results, and add `retro.md` for lessons or follow-up work if anything reusable emerges.

## Implementation results

- Updated the documented persisted entity initializers and coordinated creation sites to use `Guid.CreateVersion7()`.
- Made attachment ID generation entity-owned and removed the redundant document and run attachment caller assignments.
- Updated the direct persisted SemanticEmbedding integration fixture without adding UUID-specific tests.
- Audited every remaining production and test C# `Guid.NewGuid()` call and confirmed each is an excluded lease, security, transient, DTO/spec/runtime, document-node, or test-only identifier.
- Confirmed the EF model snapshot and migrations remain unchanged; no migration was added.

### Validation

- `dotnet build StepWise.sln -m:1` — passed with 20 existing warnings and no errors.
- `dotnet test server/StepWise.Server.csproj -m:1` — passed: 75 passed, 3 skipped, 0 failed.
- `dotnet test test/StepWise.Server.Test.csproj -m:1 --filter FullyQualifiedName~SemanticIndexing` — passed: 10 passed, 0 failed.
- `dnx dotnet-ef@10.0.11 -- migrations has-pending-model-changes --project server/StepWise.Server.csproj --startup-project server/StepWise.Server.csproj` — passed; no pending model changes.
- `git diff --check` — passed.
- Migration/model snapshot diff check — passed; no changes.

## Validation

1. Review the final source audit:
   - Search production and test C# for `Guid.NewGuid()`.
   - Verify every persisted entity-ID creation path now uses `Guid.CreateVersion7()` or Npgsql's generated-on-add behavior.
   - Verify reservations, security values, transient names, DTO/spec IDs, and test uniqueness values were not changed accidentally.
2. Run `dotnet build StepWise.sln -m:1`.
3. Run the existing server tests with `dotnet test server/StepWise.Server.csproj -m:1`.
4. Run the existing semantic persistence flow with `dotnet test test/StepWise.Server.Test.csproj -m:1 --filter FullyQualifiedName~SemanticIndexing`.
5. Run `dnx dotnet-ef@10.0.11 -- migrations has-pending-model-changes --project server/StepWise.Server.csproj --startup-project server/StepWise.Server.csproj`; expect no pending model changes.
6. Run `git diff --check` and confirm there are no migration or model-snapshot diffs.

## Expected outcome

All newly created persisted entity IDs use UUIDv7, either explicitly through the .NET platform API or implicitly through Npgsql. Existing UUIDv4 data continues to function unchanged, and non-entity GUID generation retains its current semantics.
