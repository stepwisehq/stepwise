# Findings so far

- Successful package restore does not establish runtime or source compatibility: Npgsql 11 removes `NpgsqlLargeObjectManager`, which this application's file storage uses. Parameterized `lo_get`/`lo_put` calls preserve PostgreSQL large-object data without a migration; bounded chunks keep memory usage predictable.
- Check the local dotnet tool manifest along with SDK, runtime, package, CI, and container version pins.
- Validate the live OpenAPI document after framework upgrades; structural edits to the checked-in snapshot alone cannot prove equivalence. This upgrade changed media-type interfaces, literal route casing, and serialization of untyped nullable schemas. Preserve arbitrary JSON locally where its schema is constructed.
- Integration-only projects should use the ordinary .NET SDK. The Web SDK introduced unnecessary Blazor hot-reload asset generation in this test project under .NET 11.

The user authorized the storage adaptation after research. Independent reviews found no remaining actionable issues. The full .NET suite, UI tests, generated-client checks, Release publish, both container builds, and both packaged-image smoke checks passed. No database migration was needed.

Existing Aspire/MessagePack advisories and unrelated compiler warnings were left for separate work. The alternate Docker image uses a different executable path than the root image; reuse the CI smoke script with the matching path when validating it.
