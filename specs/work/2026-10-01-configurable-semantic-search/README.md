# Plan: Configurable semantic search

## Status

- Started: 2026-10-01.
- Status: Complete. Initial implementation independently reviewed; user-requested settings/service refinement implemented, inspected and validated.
- Scope: Optional semantic search, environment app-settings defaults, and a working Docker Zoo example.

## Goal and agreed decisions

StepWise must run, publish runbooks, and search their titles and published content without an embedding service. Keep this an MVP using existing feature registration, configuration, DI, full-text search, and publication transactions.

- Introduce a feature-owned `SearchOptions` object with `SemanticEnabled`.
- Configuration key: `Search:SemanticEnabled`; prefixed environment variable: `SW_Search__SemanticEnabled`.
- Base app settings disable semantic search; Development app settings enable it. Both server and AppHost use the same settings convention. Defaults follow the runtime environment, independently of Debug/Release builds; explicit configuration wins.
- This is one deployment-wide startup setting; changing it requires restart.
- Keep real-model semantic integration coverage in normal CI. The earlier proposal to exclude it was withdrawn; only revisit if measured resource usage warrants it.
- External deployments enable the feature and supply the existing `ConnectionStrings:feature-embeddings` connection string. Example environment value: `ConnectionStrings__feature-embeddings=Endpoint=http://tei:80/v1;Model=nomic-ai/nomic-embed-text-v1.5`. The existing optional `ApiKey` field remains supported.
- The endpoint must serve the currently supported Nomic model and embedding contract. Arbitrary models, vector dimensions, and provider selection are out of scope.
- Update the full application example in [Docker Zoo](../../../docker-zoo/docker-compose.yml). The root development-infrastructure Compose file is not the requested example.

## Existing architecture and findings

- [SearchFeature.AddStepWiseSearch](../../../server/src/Search/SearchFeature.cs) currently requires a connection string and eagerly constructs the Nomic tokenizer. It owns semantic registration and also contains unconditional EF mappings and FTS seeding.
- [Program](../../../server/src/Program.cs) already loads the `SW_` environment prefix and explicitly composes features. Follow [server feature conventions](../../server-feature-conventions.md).
- [RunbookService.IndexRunbook](../../../server/src/Runbooks/RunbookService.cs) performs full-text and semantic indexing in the publication transaction. Its constructor currently requires the chunker, embedding profile, and client.
- [RunbookSearchService.SearchAsync](../../../server/src/Search/RunbookSearchService.cs) already has separate full-text and semantic candidate paths and one fusion/headline pipeline. Existing [fusion tests](../../../server/src/Search/RunbookSearchService.test.cs) prove that an empty semantic list preserves full-text ranking and the ten-result limit.
- Semantic retrieval currently does not compare the indexed and published versions. Keeping old embeddings after publishing while disabled would expose stale semantic content after re-enabling.
- [AppHost](../../../StepWise.AppHost/AppHost.cs) unconditionally creates TEI, supplies its connection, and waits for it. [TeiEmbeddingResource](../../../StepWise.AppHost/TeiEmbeddingResource.cs) specifies the pinned CPU image, model revision, token/batch limits, health endpoint, and model cache.
- The [integration factories](../../../test/src/Integration/WebApplicationFactory.cs) already separate PostgreSQL-only and real-TEI fixtures, but ordinary tests currently supply a fake embedding connection.
- [Docker Zoo](../../../docker-zoo/docker-compose.yml) currently uses PostgreSQL 14 without pgvector and old `StepWise_` configuration prefixes. These must be corrected for the example to work with the current application.

## Implementation phases

### 1. Configuration and optional runtime boundary

1. Add `SearchOptions` alongside the search feature. Bind it through `AddStepWiseSearch`, following existing options conventions. Establish one consistent app-settings default and allow normal configuration overrides. Keep feature composition explicit in `Program`.
2. When disabled, skip embedding connection parsing/validation and all model-dependent registrations. No tokenizer load, chunking, embedding HTTP requests, or semantic candidate queries should occur.
3. When enabled, require a usable connection string and report missing/invalid endpoint or model configuration clearly at startup. Keep the existing supported model, API key, client retry, and timeout behavior.
4. Keep indexing, full-text/semantic querying, and their optional model dependencies in the existing `RunbookSearchService`. `RunbookService` delegates indexing and authorized search to it. Reuse `SemanticChunker`, `NomicEmbeddingProfile`, and `OpenAiEmbeddingClient` directly; no additional inference wrapper, provider interfaces, service-locator lookups, or feature-flag framework. Indexing still participates in the existing publication transaction.

Verification: focused registration tests prove disabled startup ignores missing/invalid embedding configuration and enabled startup rejects invalid configuration. Verify base/Development app-settings behavior and explicit overrides for both server and AppHost. Retain behavior-focused integration coverage rather than testing every service registration.

### 2. Search, publishing, and transitions

Depends on phase 1.

1. In `RunbookSearchService`, return no semantic candidates when the optional capability is absent. Reuse full-text query construction, fusion, snippets, authorization, organization scoping, and cancellation behavior.
2. In `IndexRunbook`, always preserve document extraction, contributor metadata, and full-text upsert. Only chunk and generate vectors when enabled.
3. On content publication, remove the document's previous embedding set inside the existing transaction, and insert its replacement only when semantic generation is enabled. This makes publication while disabled invalidate stale vectors.
4. On metadata-only changes, preserve valid embeddings and synchronize ownership metadata as today. Preserve embedding cleanup during runbook/document deletion in both modes.
5. Keep enabled failure behavior: inference failures roll back publication; query failures/timeouts fall back to full-text search; caller cancellation propagates.
6. Keep EF mappings, pgvector, and migrations unconditional. Re-enabling reuses unchanged embeddings; documents published while disabled receive embeddings on their next publication. No automatic backfill.

Verification: PostgreSQL integration tests with no embedding endpoint cover startup, publish/republish, rename, keyword search, organization isolation, and no generated embeddings. Seed existing vectors to cover preservation during metadata updates, invalidation during disabled publication, and deletion. Include a mode-transition assertion that stale semantic content cannot return after re-enabling. Retain existing enabled-mode lifecycle, rollback, hybrid ranking, fallback, and cancellation coverage.

### 3. Aspire and Docker Zoo

Can proceed alongside phase 2 after phase 1 fixes the configuration contract.

1. Make AppHost resolve the same setting/default, including the `SW_` prefix, and pass the effective value explicitly to the server. Keep the configuration contract small; avoid duplicated policy or extra projects solely for one option.
2. Add TEI, its connection environment variable, and the server wait dependency only when enabled. Disabled startup must not create/start the model resource or trigger model downloads.
3. Update Docker Zoo to explicitly enable semantic search for its Release server and set the internal TEI `/v1` endpoint through the existing connection string.
4. Add the same pinned TEI CPU image/model revision and operational limits as Aspire, a persistent model cache, and readiness ordering. Verify that the healthcheck command actually exists in the pinned container image and allow for first-run model download/loading.
5. Use a pgvector-capable PostgreSQL image compatible with the application's schema. If matching the current PostgreSQL 18 Aspire image, use its correct data path and a new example volume name; never silently reuse the old PostgreSQL 14 data directory. Explain migration/backup requirements for existing example data without deleting any volumes.
6. Correct obsolete configuration prefixes and ensure the full example has the database/migration/server binding configuration needed to boot a fresh Release image. Remove obsolete Compose syntax only where it directly helps this example.
7. Keep the configuration to enablement plus endpoint; explain how to disable semantic search and omit TEI without leaving a mandatory dependency on it. A documented small edit to the example is sufficient; avoid elaborate profile/overlay infrastructure.

Verification: inspect the AppHost model in both modes; enabled forwards a connection and waits for TEI, disabled has neither. Validate Docker Zoo with `docker compose config`, then smoke-test a locally built Release image with disposable validation-owned data: fresh startup, publish, and search with TEI; also verify disabled startup/publication/search with no TEI. Use Aspire CLI for AppHost lifecycle and Docker Compose for the user-requested Compose example. Do not disturb unrelated running stacks or existing data.

### 4. Tests, documentation, and handoff

Depends on phases 2 and 3.

1. Make the ordinary integration factory explicitly semantic-off and omit the fake connection. Make the semantic factory explicitly semantic-on with the real endpoint. Tests must not depend on ambient user secrets or feature defaults.
2. Keep the existing full CI test command and real-model tests. A category can be added only if useful for selecting tests; do not exclude semantic coverage from CI.
3. Update the root README and add/update Docker Zoo documentation with defaults, restart semantics, exact enablement/endpoint settings, optional API key, supported-model constraint, first-download/cache behavior, PostgreSQL requirements, mode transitions, and runnable image/Compose instructions.
4. Record actual commands/results and any unverified limitations in this work record. Add a short `retro.md` with lessons/follow-ups when implementation is complete.
5. Handoff for an independent review of every changed file. Review configuration precedence/defaults, optional DI, no-inference paths, stale vector handling, transaction semantics, Compose boot/readiness, and test effectiveness. Address substantive findings and rerun relevant checks before final completion.

## Validation commands and acceptance criteria

- Use `-m:1` for dotnet commands and pnpm for Node packages.
- Run focused unit and PostgreSQL tests while iterating, then `dotnet test StepWise.sln -m:1 --configuration Debug` for the complete suite, including the real-model semantic integration tests.
- Validate Release with `dotnet build server/StepWise.Server.csproj -m:1 --configuration Release` and the Release-container smoke test; use the repo's existing publish/image process when building the Compose test image.
- Run `docker compose -f docker-zoo/docker-compose.yml config` and the isolated Compose smoke tests described above.
- Use `aspire start --isolated --apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive`, resource readiness, and describe commands as appropriate for each configured mode. Follow the local Aspire skills and inspect unfamiliar APIs before editing.
- Disabled acceptance: server starts with no embedding endpoint, no tokenizer/model/client is loaded, keyword search and publishing work, and no model container is needed.
- Enabled acceptance: explicit endpoint configuration works in Release/Docker Zoo; existing semantic functionality and failure semantics are retained.
- Transition acceptance: republishing while disabled cannot leave stale embeddings visible after re-enabling.
- Defaults acceptance: base settings off and Development settings on, independently of build configuration; explicit overrides work and AppHost/server agree.
- CI acceptance: both feature modes are covered, including real-model semantic tests.

## Scope exclusions

No live admin toggle, per-organization/workspace setting, provider/model abstraction, automatic backfill, UI/API contract change, removal of pgvector, or unrelated deployment/CI modernization. No commit, push, or PR is requested.

## Implementation and review results

Implemented on 2026-10-01 in the shared worktree. No commits, pushes, PRs, CI
exclusions, or unrelated deployment changes were made.

### Completed phases

1. **Configuration/runtime:** [SearchOptions](../../../server/src/Search/SearchOptions.cs)
   is a plain feature-owned options object. Base/Development settings in both hosts
   define defaults; there is no preprocessor switch or shared-source linking.
   Disabled registration ignores embedding configuration and does not load inference
   services. AppHost/server retain normal command-line precedence after `SW_`.
2. **Publication/search:** [RunbookSearchService](../../../server/src/Search/RunbookSearchService.cs)
   owns indexing, full-text/semantic retrieval, fusion and snippets. RunbookService
   delegates to it without embedding dependencies. Content publication deletes the
   previous vector set in the existing transaction and inserts replacements only
   when enabled. Metadata edits preserve vectors and synchronize ownership.
   Mappings/migrations remain unconditional; no automatic backfill was added.
3. **Aspire/Compose:** AppHost forwards effective enablement and creates TEI,
   its connection and wait only when enabled. Docker Zoo now uses the matching
   pinned TEI CPU image/revision/limits, project-scoped cache, real readiness,
   PostgreSQL 18 pgvector and a new data volume mounted at the correct parent path.
   Current `SW_` settings enable migrations and override the existing Kestrel
   endpoint with HTTP. The old PostgreSQL 14 volume is not reused or deleted.
4. **Tests/docs:** ordinary factories explicitly disable semantics without a fake
   connection; real-model factories explicitly enable it. Added configuration and
   PostgreSQL-only lifecycle coverage plus a real-model off/on transition test.
   Updated the [root guide](../../../README.md) and added the
   [Docker Zoo guide](../../../docker-zoo/README.md). Real semantic CI coverage and
   the full test command remain unchanged.

### Initial validation (before the settings/service refinement)

| Check | Command/approach | Result |
| --- | --- | --- |
| Restore | `dotnet restore StepWise.sln -m:1` | Passed. The new worktree initially had no restore assets. |
| Debug build | `dotnet build StepWise.sln -m:1 --configuration Debug --no-restore` after restore | Passed; existing warnings. |
| Focused checks | `dotnet test StepWise.sln -m:1 --configuration Debug --filter 'FullyQualifiedName~SearchFeatureTests\|FullyQualifiedName~KeywordIndexingTests\|FullyQualifiedName~DisablePublishReenable'` | Configuration and keyword tests passed; the first transition attempt exposed Npgsql password redaction when reusing an opened connection string. Fixed by exposing the fixture's original connection string; transition passes in the complete suite. |
| Full Debug suite | `dotnet test StepWise.sln -m:1 --configuration Debug` | Passed: server 86 passed / 3 existing skips; integration 130 passed / 0 skipped; core 4 passed. Total 220 passed, 3 existing skips. Prose reports no discovered tests, as before. Real TEI tests run, including lifecycle, rollback, invalid responses, timeout/cancellation, ranking and transition coverage. |
| Ambient override regression | `SW_Search__SemanticEnabled=true dotnet test test/StepWise.Server.Test.csproj -m:1 --configuration Debug --filter FullyQualifiedName~KeywordIndexingTests` | Passed: 2 tests; disabled fixtures stay disabled. |
| Final complete suite | `SW_Search__SemanticEnabled=true dotnet test StepWise.sln -m:1 --configuration Debug` | Passed again: 220 passed, 3 existing skips; all 130 integration tests passed, including real TEI. |
| Release build/publish | `dotnet build server/StepWise.Server.csproj -m:1 --configuration Release`; `dotnet publish server/StepWise.Server.csproj -m:1 --configuration Release` | Passed against final runtime changes; build has 17 existing warnings and zero errors. Release publish includes the pnpm-built UI. |
| Release defaults probe | Temporary .NET console compiled the shared options source in Release; checked empty config, explicit true/false and `SW_` environment binding | Passed: default off and both explicit values override it. Actual Release-container startup with no setting/endpoint also passed. Debug default is covered by the repository tests. |
| Compose syntax | `docker compose -f docker-zoo/docker-compose.yml config --quiet` | Passed. |
| TEI health tool | `docker run --rm --entrypoint /bin/sh <pinned TEI image> -c 'command -v curl; command -v wget; cat /etc/os-release'` | `/usr/bin/curl` exists in the pinned CPU image; Compose's `/health` check works. |
| Aspire disabled | `SW_Search__SemanticEnabled=false aspire start --isolated --apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive`; `aspire wait server ...`; `aspire describe --format Json --include-hidden ...` | Healthy server; no embedding resource, connection or wait. |
| Aspire enabled | Same isolated start with `SW_Search__SemanticEnabled=true`, then wait for `feature-embeddings` and `server` and describe | Both healthy; server receives `True`, internal `/v1` connection and a TEI wait relationship. |
| Final Aspire precedence | `SW_Search__SemanticEnabled=true aspire start --isolated --apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive -- Search:SemanticEnabled=false`, then wait/describe | Healthy server; forwarded `False`; no TEI resource, connection or wait. |
| Release image | `docker build -t stepwise-semantic-validation:local .` after final publish | Passed using the repository's root Dockerfile. |
| Release Compose off | Validation-owned copy of Docker Zoo with TEI/service dependency/connection and semantic setting removed; `docker compose -p stepwise-semantic-validation-off -f <temporary config> up -d --wait --wait-timeout 180` | Fresh migrations/startup passed with Release's default off, no endpoint and no model container. Authenticated publish, title/content search, rename and republish passed; zero embeddings. |
| Release Compose on | Validation-owned copy of Docker Zoo; `docker compose -p stepwise-semantic-validation-on -f <temporary config> up -d --wait --wait-timeout 900` | Fresh startup, authenticated publish, keyword/title search, semantic-only query, rename and republish passed. Stored vectors have 768 dimensions. Initial empty-cache download and later cache reuse both succeeded. |
| Patch hygiene | `git diff --check` | Passed. |

Compose smoke copies used random host ports, the locally built image and fresh,
project-scoped networks/data/cache. Validation-only auth settings and smtp4dev let
the harness register/login; it confirmed only its test account via SQL and inserted
drafts via SQL before calling the real publish API. Search/publication used the real
Release server and, in enabled mode, the real pinned TEI service. The off copy omitted
the flag entirely to verify the actual Release default. The final image was exercised
in both modes after the last runtime change.

During validation, a rendered `docker compose config` copy initially retained an
explicit network name, making the two harness stacks share DNS aliases. Those
validation stacks were stopped and rebuilt with project-scoped networks and fresh
validation databases before final acceptance. An initial readiness retry also needed
to tolerate an HTTP connection closing before server startup finished. These were
harness corrections; neither is a remaining application defect.

All three validation AppHost runs were stopped using the selected AppHost path.
Both validation Compose projects and their disposable volumes were removed with
`down -v`; existing application stacks/data and the shared Aspire/test model caches
were preserved. The locally built validation image remains available for review.

### Limits and review handoff

- Local validation passed; remote CI itself was not dispatched. Existing CI still
  runs the full Debug suite and real-model semantic tests.
- No PostgreSQL 14-to-18 data migration was attempted. The example deliberately
  uses a fresh volume; backup/migration guidance is documented.
- An external authenticated embedding service was not exercised; the existing SDK
  credential path is retained.
- Resource use was not benchmarked. Real semantic coverage has not been removed.
- The initial independent review found no actionable correctness defects. Subsequent
  user feedback requested the simpler service boundary, app-settings defaults and
  fewer registration-detail assertions described below.


### User-requested refinement

- Replace compile-time defaults with `Search:SemanticEnabled=false` in base settings
  and `true` in Development settings for both server and AppHost. Remove shared
  compilation of the options source and the options class's configuration helper.
- Remove the embedding-only `SemanticSearch` wrapper. The existing
  `RunbookSearchService` owns indexing and querying; `RunbookService` now takes
  only that search dependency. Keep authorization and publication orchestration
  in their existing owners.
- Trim feature tests to disabled startup with missing/invalid configuration and
  enabled startup configuration errors. Retain the keyword and real-model
  lifecycle/transition tests, dropping the removed wrapper's registration assertions.
- Finish search ownership by moving the service and its tests into `Search`, using
  the `StepWise.Search` namespace and registering the scoped service in
  `SearchFeature`. Registration is unconditional so keyword search remains available
  when inference is disabled. `RunbooksFeature` only registers runbook services.
  This supersedes the original hybrid-search plan's service placement in Runbooks.
- Refinement validation:
  - `dotnet test StepWise.sln -m:1 --configuration Debug` passed all 130 integration
    tests (including real TEI and transitions) and 4 core tests. The server run
    exposed an embedding-client fixture that relied on the old Debug default;
    fixed its configuration to explicitly enable semantic search.
  - `dotnet test server/StepWise.Server.csproj -m:1 --configuration Debug` then
    passed all 80 server tests, with 3 existing skips. Combined final results:
    **214 passed, 3 existing skips**. Six registration-detail/default test cases
    were removed; lifecycle, ranking, fallback and cancellation coverage remains.
  - `dotnet build StepWise.AppHost/StepWise.AppHost.csproj -m:1 --configuration Release`
    passed, including the server; 17 existing warnings, zero errors.
  - Parsed the actual base/Development JSON for both hosts and verified off/on
    respectively. The Release server output includes those same settings.
  - Started an isolated AppHost with no semantic override, waited for TEI and server,
    and verified both healthy: Development settings alone enable the model. Stopped
    the validation-owned AppHost afterward.
  - `git diff --check` passed. Inspected the moved indexing code against its prior
    implementation; transaction ownership, metadata updates and stale-vector
    invalidation are preserved.
  - The earlier Compose smoke checks were not repeated for this refinement;
    Compose configuration is unchanged, while current service behavior is covered
    by integration tests and the current Release build.
  - After moving the service, namespace, tests and registration into Search, reran
    `dotnet test StepWise.sln -m:1 --configuration Debug`: **214 passed, 3 existing
    skips**, including all 130 integration tests. `git diff --check` also passed.
