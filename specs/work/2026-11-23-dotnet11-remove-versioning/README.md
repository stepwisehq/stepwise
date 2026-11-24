# .NET 11 and API versioning removal

Status: complete. Implementation, validation, and independent reviews passed.

## Scope

Upgrade the SDK, target frameworks, ASP.NET Core, EF Core, Microsoft.Extensions packages, CI, and container runtimes to .NET 11. Include the required EF provider and OpenAI dependency updates. Remove Asp.Versioning while retaining existing `/api/v1/...` routes and `/swagger/1/swagger.json`. Replace the removed Npgsql large-object wrapper with bounded, parameterized PostgreSQL function calls, preserving existing OIDs, data, pipes, and upload transaction ownership. Rename the implementation to `PgBlobStorage.cs`. Leave unrelated dependencies and application behavior unchanged.

## Phases

1. Research framework requirements and versioning usage with GPT 6.1 Sol agents — complete.
2. Implement framework updates, versioning removal, and authorized storage adaptation with GPT 6.1 Sol agents — complete.
3. Validate restore, tests, generated API client, and Release packaging — complete.
4. Obtain independent agent reviews and resolve findings — complete, no remaining actionable findings.

## Validation

Installed .NET 11 GA SDK 11.0.100. Frozen pnpm install, existing ProseMirror prebuild, solution restore with the final EF11 package set, API generation/check, and whitespace checks passed. UI tests: 118 passed, one skipped.

The renamed `PgBlobStorage.cs` uses parameterized PostgreSQL function calls in bounded 64 KiB chunks. Download pipes retain backpressure and uploads retain the caller's transaction. Four new integration cases cover existing OIDs, empty/multi-chunk content, and rollback of file metadata plus the large object.

Targeted OpenAPI and storage tests: 10 passed. Live OpenAPI captured and generated client drift checks passed; temporary capture code removed. The generated client retains existing request URLs and shapes, with only the unused `ApiVersion` type/export removed.

Framework compatibility fixes include concrete OpenAPI media-type mutation, preserving nullable arbitrary JSON fields, preserving lowercase literal API paths, and changing the integration test project from Web SDK to ordinary .NET SDK with explicit imports. A clean Web SDK test build generated unmatched Blazor hot-reload asset endpoints; the ordinary SDK matches this test-only project's contents. Local dotnet-ef tool restore and version check passed at 11.0.0.

Full .NET suite passed: 415 passed, three existing skips (235 server, 166 integration, 14 core). This includes semantic indexing/search with EF11 and pgvector. The existing prose project reports no discoverable tests. After replacing boxed offset values with typed Npgsql parameters, all four storage cases passed again and final Release publish succeeded, including the production UI build.

Both Dockerfiles built successfully. Both images passed Production API, database migrations/initialization/pgvector, SPA asset, and non-root executable smoke checks by immutable image ID. The existing smoke script assumes the root image's `/stepwise/StepWise.Server` path; for the alternate image, a temporary copy changed only that assertion to `/home/stepwise/StepWise.Server`. The repository smoke script is unchanged. Disposable test containers and networks were cleaned up. No commit, push, or deployment performed. Existing compiler warnings and Aspire/MessagePack package advisories remain outside this focused change.

Validation logs: `/tmp/stepwise-dotnet11-final-tests.log`, `/tmp/stepwise-dotnet11-storage-final.log`, `/tmp/stepwise-dotnet11-final-publish.log`, `/tmp/stepwise-dotnet11-ui-tests.log`, `/tmp/stepwise-dotnet11-image-smoke.log`, `/tmp/stepwise-dotnet11-server-image-smoke-final.log`. Test results: `/tmp/stepwise-dotnet11-results/`.

The active `FileSystem` calls `PgBlobStorage` for uploads/downloads. The user approved replacing the removed wrapper after research confirmed the [official migration guidance](https://www.npgsql.org/doc/release-notes/11.0.html#removed-deprecated-large-object-apis): call PostgreSQL large-object functions directly; existing data needs no migration. Use `lo_create`, bounded `lo_get`/`lo_put`, and the existing transaction boundaries.

## Reviews

Independent GPT 6.1 Sol reviews found one stale Docker example prerequisite, now corrected. Subsequent reviews found no actionable issues with EF11 package alignment, the blob-storage adaptation and regression coverage, the ordinary test SDK, or the OpenAPI compatibility changes. The local dotnet-ef tool pin was aligned to 11.0.0. Pgvector runtime compatibility remains part of full-suite validation.
