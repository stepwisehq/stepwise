# Plan: Semantic Embedding Generation and Storage

- **Started:** 2026-09-22
- **Status:** Complete; document-ownership revision implemented and validated on 2026-09-22.
- **Phase:** Phase 2, building on the semantic chunker.
- **Planning basis:** The user's phase-2 request, current implementation, and primary technical documentation. Existing specs and plans were not consulted.
- **Design revision:** The document-owned parent/child model in this record supersedes both the original flat per-chunk entity design and the intermediate runbook-owned parent.

Generate Ollama embeddings alongside runbook FTS indexing and store the current indexed document in PostgreSQL as one document-owned semantic-embedding parent with ordered pgvector chunk children. Runbook publishing controls when indexing occurs; the `Doc` owns the content snapshot and persisted embedding set.

## Decisions

- Use the existing `nomic-embed-text:v1.5` Ollama resource, producing 768-dimensional embeddings with its verified 2,048-token artifact context.
- Embedding failure rolls back publishing. The user explicitly selected this behavior.
- Generate through the current FTS indexing path, without backfilling existing documents. The user explicitly selected this scope.
- Store one current `SemanticEmbedding` parent per indexed document and multiple `SemanticEmbeddingChunk` children keyed by parent and ordinal.
- Persist document ID, indexed snapshot version, and denormalized organization/workspace ownership on the parent. Do not persist runbook identity, model identity, dimensions, or token counts.
- Keep token counts only on in-memory chunks for input budgeting and tests; do not persist them.
- Do not duplicate tenant or document metadata on chunk rows. Revisit selective duplication only when search and ANN indexing provide a concrete query shape.
- Keep runbook publication as the trigger; document ownership does not automatically index other documents.
- Keep existing chunker coverage and add a few integration smoke tests.
- Prefix new search-feature files and types with `Semantic`.
- Use concrete services and framework primitives; avoid provider registries, unnecessary interfaces, and configuration for hypothetical requirements.

## Implementation outcome

- Added shared Nomic input preparation and FastBert counting for the complete `search_document: ` input.
- Added a concrete native Ollama `/api/embed` client with batching, `truncate: false`, explicit context, response cardinality, dimension, and finite-value validation.
- Added document-owned parent/child pgvector storage with parent-owned tenant and indexed-snapshot metadata; ordered children own only source text/positions and vectors. The EF migration uses the pgvector PostgreSQL 18 image and cascading document-parent-child relationships.
- Integrated embedding generation and document-keyed replacement into the existing FTS indexing hook and publication transaction. Metadata-only updates preserve vectors, empty publications retain a parent with zero children without inference, document deletion cascades through the embedding set, and runbook deletion explicitly removes the embedding while leaving its document intact.
- Added the three planned broad integration smoke tests using real PostgreSQL, pgvector, and Ollama resources.

Compatibility was checked before adding the dependency. `Pgvector.EntityFrameworkCore` 0.3.0 is the current stable package, targets .NET 8, and declares Npgsql EF Core 9.0.1 as its minimum; restore, migration generation/application, EF vector round-trips, and Release compilation succeeded with this repository's .NET/EF/Npgsql 10 stack. The native Ollama API contract supports the selected `input`, `truncate`, and `options.num_ctx` request fields.

The planned 8,192-token assumption did not hold for the exact deployed artifact. Its manifest advertises `num_ctx 8192`, but `/api/show` reports `nomic-bert.context_length = 2048`, and real `truncate: false` probes reject inputs beyond that model limit even when `num_ctx` is 8,192. The user approved using the verified 2,048 limit while preserving the exact model and no-truncation behavior.

## Steps

### Phase A: Input preparation, generation, and storage

**1. Make Nomic input preparation and counting consistent.**

The existing [SemanticEmbeddingProvider](../../../server/src/Search/SemanticEmbeddingProvider.cs) already owns FastBert token counting.

- Keep raw token counting available for existing tests.
- Add one shared document-input preparation method that prepends `search_document: `.
- Make [SemanticChunker](../../../server/src/Search/SemanticChunker.cs) budget against the complete prepared input, including special tokens.
- Keep chunk text and positions tied to the original document; the prefix belongs only to embedding input. Keep the prepared-input token count on the in-memory `SemanticChunk` for budgeting and tests, not persistence.
- Define the model, expected dimensions, and context limit together as fixed Nomic settings. Expose only the connection configuration needed to reach Ollama.

Ollama has no documented standalone counting endpoint. Its embedding response reports token usage after generation, so FastBert remains the local counting mechanism. Validate the effective 2,048-token artifact context and tokenizer behavior through integration coverage.

**2. Add concrete Ollama generation — depends on step 1; parallel with step 3.**

Add `SemanticEmbeddingClient.cs` in the [search feature](../../../server/src/Search) as a typed HTTP client for the native `/api/embed` endpoint.

- Use the existing Aspire-provided model connection.
- Send prepared chunk inputs as a batch, preserving their order.
- Set `truncate: false`; silently truncated embeddings would invalidate chunk coverage.
- Propagate cancellation and let generation failures reach the caller.
- Validate that the response contains one finite, 768-dimensional vector per input.
- Skip the request for empty chunk collections.

Use small request/response records in the same file. No provider interface, routing layer, custom retry system, or normalization pass is needed.

Register search services through [SearchFeature](../../../server/src/Search/SearchFeature.cs), called explicitly from [Program](../../../server/src/Program.cs).

**3. Add document-owned vector storage — parallel with steps 1–2.**

Add the persistence parent in `SemanticEmbedding.cs` and its child in `SemanticEmbeddingChunk.cs` in the [search feature](../../../server/src/Search), distinct from the existing in-memory `SemanticChunk` record.

| Entity | Stored data | Purpose |
| --- | --- | --- |
| `SemanticEmbedding` parent | ID; organization and workspace IDs; document ID; indexed snapshot version | Own the current indexed-document identity and tenant metadata once. |
| `SemanticEmbeddingChunk` child | Embedding ID; ordinal; text; from/to positions; vector | Preserve ordered, traceable source chunks without repeating parent metadata. |

Use PostgreSQL `vector` without a fixed dimension declaration. Validate every returned vector against the fixed configured Nomic dimension in the Ollama client. Do not add a cross-table trigger or persist model/dimension metadata for this MVP.

Relational design:

- Parent primary key: `id`; unique `document_id` enforces one current parent per indexed document.
- Child primary key: `(embedding_id, ordinal)`.
- Cascading foreign key from document to parent and from parent to children.
- Parent tenant index on `(org_id, workspace_id)`.
- Store only the current parent and child set; no parallel model generations or history. Shared-document ownership is outside this MVP.

Configure the entity through `SearchFeature.ConfigureSearch`, add its set to `StepWiseDbContext`, and add pgvector mapping in `AddStepWiseDatabase`. Add an EF Core 10-compatible pgvector dependency and generate a migration enabling the extension and creating the table.

Both the AppHost and integration database currently use plain PostgreSQL 18. Switch them to a pinned pgvector-capable PostgreSQL 18 image. Keep the database major version unchanged. Any separately managed deployment database must also have the extension available before applying the migration; deployment changes are outside this phase.

**Phase A verification:** Build the server, run existing chunker tests, apply the migration to an isolated database, and verify a vector round-trip through EF Core.

### Phase B: Atomic FTS and semantic indexing

**4. Integrate atomic indexing — depends on steps 1–3.**

Use [RunbookService.IndexRunbook](../../../server/src/Runbooks/RunbookService.cs), the existing FTS write point.

1. Reuse the already parsed document node and its snapshot identity.
2. Chunk it and generate the complete embedding batch before mutating either index.
3. Within the same transaction, upsert FTS and replace the document's semantic parent, allowing the parent cascade to replace its children.
4. Commit only when this method owns the transaction, following [UseExistingOrNewTransaction](../../../core/StepWise.Core/Data/DatabaseFacadeExtensions.cs).

Preserve the existing distinction between content and metadata updates:

- **Published document available:** replace the semantic parent and all children after the complete generated batch is ready.
- **Empty document:** replace with a current parent containing zero children without calling Ollama.
- **Metadata-only update:** preserve the parent and children while synchronizing parent tenant metadata from the owning document; do not load draft content to generate embeddings.
- **Document deletion:** cascade from document to parent and then children.
- **Runbook deletion:** explicitly remove the runbook document's embedding set in the same save while leaving the document intact, preserving current cleanup behavior.

[PublishRunbook](../../../server/src/Runbooks/Controller.cs) already owns a transaction and document lock. Ollama inference therefore extends that transaction's duration. Accept this explicit MVP tradeoff; failures roll back publication, FTS, and embeddings together. Reuse the existing transaction rather than introducing a nested transaction.

Creating an unpublished runbook currently does not create FTS records. Keep that lifecycle. The existing rename operation saves the runbook before indexing; this phase does not redesign that operation's transaction boundary.

**Phase B verification:** Publish and republish through the actual application path. Confirm atomic replacement of FTS and the semantic parent/children and rollback on an embedding failure.

### Phase C: Integration coverage and validation

**5. Add a few wide-net smoke tests — depends on step 4.**

Reuse the existing integration fixture, adding real Ollama coverage specifically for semantic tests.

1. **Publish and read back:** publish representative content; verify FTS, document ownership, source positions/version, configured vector dimensions, and vector persistence. Include a near-limit input to validate FastBert counting against Ollama with truncation disabled.
2. **Lifecycle and isolation:** publish in two organizations, republish one document, rename it, publish empty content, delete its runbook, and delete an orphaned document. Verify one-parent-per-document replacement, ordered children, metadata preservation, an empty parent with zero children, both cleanup paths, and unaffected neighboring data.
3. **Failure atomicity:** force an embedding request failure during republish and verify that the previous publication, FTS record, and embeddings remain intact.

Keep [SemanticChunker.test.cs](../../../server/src/Search/SemanticChunker.test.cs), adjusting assertions only where the prepared-input token budget changes. Avoid a new tokenizer unit-test matrix or mocks of EF Core.

## Relevant files

All repository links below are relative to this work record.

| File | Planned change or reference |
| --- | --- |
| [SemanticEmbeddingProvider.cs](../../../server/src/Search/SemanticEmbeddingProvider.cs) | Reuse `CountTokens`; centralize Nomic document-input preparation and fixed model settings. |
| [SemanticChunker.cs](../../../server/src/Search/SemanticChunker.cs) | Budget and count the prepared embedding input while preserving source text and positions. |
| [SemanticChunker.test.cs](../../../server/src/Search/SemanticChunker.test.cs) | Retain existing tests; adjust prepared-input count assertions. |
| [SemanticTestDocuments.test.cs](../../../server/src/Search/SemanticTestDocuments.test.cs) | Reuse representative document fixtures. |
| [SearchFeature.cs](../../../server/src/Search/SearchFeature.cs) | Add service registration and semantic entity/extension/index configuration in `ConfigureSearch`. |
| `server/src/Search/SemanticEmbeddingClient.cs` — new | Concrete typed Ollama client and local request/response records. |
| `server/src/Search/SemanticEmbedding.cs` — new | Current document-owned indexed-snapshot parent with tenant metadata. |
| `server/src/Search/SemanticEmbeddingChunk.cs` — new | Ordered source chunk and vector child. |
| [RunbookService.cs](../../../server/src/Runbooks/RunbookService.cs) | Integrate generation and transactional replacement in `IndexRunbook`. |
| [Controller.cs](../../../server/src/Runbooks/Controller.cs) | Keep publish/rename indexing behavior and explicitly clean semantic storage when deleting a runbook without its document. |
| [DatabaseFacadeExtensions.cs](../../../core/StepWise.Core/Data/DatabaseFacadeExtensions.cs) | Reuse `UseExistingOrNewTransaction` ownership pattern. |
| [DbContext.cs](../../../server/src/Data/DbContext.cs) | Add the semantic entity set. |
| [DatabaseConfiguration.cs](../../../server/src/Data/DatabaseConfiguration.cs) | Add pgvector mapping to pooled Npgsql context configuration. |
| [Data/](../../../server/src/Data) | Add the generated migration and update the EF model snapshot. |
| [Directory.Packages.props](../../../Directory.Packages.props) and [StepWise.Server.csproj](../../../server/StepWise.Server.csproj) | Add compatible pgvector dependencies. |
| [Program.cs](../../../server/src/Program.cs) | Explicitly compose search service registration. |
| [AppHost.cs](../../../StepWise.AppHost/AppHost.cs) | Keep the existing Ollama model resource; use a pgvector-capable PostgreSQL 18 image. |
| [WebApplicationFactory.cs](../../../test/src/Integration/WebApplicationFactory.cs) | Use pgvector-capable PostgreSQL and provide real Ollama resources for semantic integration coverage. |
| `test/src/Integration/SemanticIndexing.test.cs` — new | Wide-net publish, lifecycle/isolation, and rollback smoke coverage. |

## Verification

Execute during implementation:

1. Restore and build with `-m:1` on `dotnet` commands.
2. Run `dotnet test server/StepWise.Server.csproj -m:1 --filter FullyQualifiedName~SemanticChunkerTests`.
3. Apply migrations to an isolated PostgreSQL 18 instance with pgvector. Verify extension creation, document uniqueness/ownership, parent/child cardinality, and both cleanup paths.
4. Run the new semantic integration tests against PostgreSQL and Ollama with `dotnet test test/StepWise.Server.Test.csproj -m:1 --filter FullyQualifiedName~SemanticIndexing`.
5. Verify the three smoke scenarios in step 5, including a near-limit prepared input and a failed republish.
6. Run `dotnet build server/StepWise.Server.csproj -m:1 -c Release`; verify test exclusion and tokenizer resource packaging.

Validation completed on 2026-09-22:

- `dotnet test server/StepWise.Server.csproj -m:1 --filter FullyQualifiedName~SemanticChunkerTests` — passed 4/4.
- `dotnet test server/StepWise.Server.csproj -m:1` — passed 45/45 runnable tests with 3 existing skips after rebasing onto the latest `main`.
- `dotnet test test/StepWise.Server.Test.csproj -m:1 --filter FullyQualifiedName~SemanticIndexing` — passed 3/3 against real Ollama and an isolated pgvector PostgreSQL 18 database. This applied the regenerated migration and covered near-limit no-truncation generation, document-owned parent/ordered-child readback, absence of persisted token/model/dimension fields, tenant isolation, document-keyed replacement, metadata preservation, an empty parent without inference, explicit runbook cleanup while retaining its document, document-parent-child cascading, and failed-publication rollback.
- `dotnet test test/StepWise.Server.Test.csproj -m:1` — passed the complete integration project, 15/15, including the upstream OpenAPI coverage that shared the resolved test-factory constructor.
- `dnx dotnet-ef@10.0.11 -- migrations has-pending-model-changes ... --no-build` — reported no model changes since the regenerated migration.
- `dotnet build server/StepWise.Server.csproj -m:1 -c Release` — succeeded with 0 errors and 18 existing-code warnings. The release output contains `resources/SemanticNomicTokenizer.json` and excludes semantic test types.
- `aspire start --apphost StepWise.AppHost/StepWise.AppHost.csproj --isolated --non-interactive`, `aspire wait server --non-interactive`, and `aspire describe --non-interactive --format Json` — server, pgvector PostgreSQL, database, Ollama, and `nomic-embed-text:v1.5` model all reached healthy state. `aspire stop --non-interactive` completed successfully.

## Ownership and future search rationale

Do not create HNSW indexes or partitions in this phase.

Embeddings represent a document's content at an indexed snapshot. Runbook publishing determines when that document is indexed, while the product entity determines future search visibility, permissions, and navigation. Owning storage by `Doc` leaves room for non-runbook documents without introducing a generic content abstraction or automatically indexing every document.

The MVP has one fixed embedding contract in application code and does not persist dimensions or embedding-space identity. If multiple models or preparation conventions are introduced, schema and replacement semantics must be revisited before those embeddings can coexist safely.

Future HNSW expression/partial indexes may require selectively duplicating tenant or embedding-space keys onto children so the indexed predicate is local to the vector row. Defer that denormalization until search integration establishes the actual query and partitioning shape.

Tenant partitioning addresses a separate concern: filtered ANN searches can lose recall or spend work scanning other tenants. Model-specific partial indexes alone do not solve that. Hash partitioning reduces the shared pool but does not isolate each tenant's ANN graph.

When search arrives, measure tenant chunk counts, filter selectivity, recall, and latency before choosing shared indexes or tenant partitions. Document count alone is insufficient: 50,000 documents averaging 20 chunks means one million vectors, approximately 3.08 GB of vector payload at 768 dimensions, before text and indexes.

## Scope boundaries

Included: local token counting, Ollama document embeddings, transactional generation/storage at the existing FTS hook, document/snapshot source traceability, tenant metadata, migrations, and focused integration coverage.

Excluded: search endpoints, ranking, ANN indexes, partition provisioning, full multi-provider support, organization/workspace provider selection UI or configuration, backfill, background jobs, automatic retry workflows, embedding history, and incremental embedding reuse.

## References

- [Ollama embed API](https://docs.ollama.com/api/embed): batch inputs, truncation control, and post-generation token usage.
- [Ollama embedding capabilities](https://docs.ollama.com/capabilities/embeddings): normalized embedding output.
- [Nomic model card](https://huggingface.co/nomic-ai/nomic-embed-text-v1.5): task prefixes and native dimensions.
- [Ollama Nomic v1.5 model](https://ollama.com/library/nomic-embed-text:v1.5): deployed model context configuration.
- [Nomic tokenizer configuration](https://huggingface.co/nomic-ai/nomic-embed-text-v1.5/blob/main/tokenizer_config.json): tokenizer conventions.
- [pgvector filtering](https://github.com/pgvector/pgvector#filtering) and [multitenancy](https://github.com/pgvector/pgvector#multitenancy): tenant filtering and partitioning considerations.
- [pgvector vector type](https://github.com/pgvector/pgvector#vector-type) and [HNSW](https://github.com/pgvector/pgvector#hnsw): storage size and index limits.
- [PostgreSQL partitioning limitations](https://www.postgresql.org/docs/current/ddl-partitioning.html#DDL-PARTITIONING-DECLARATIVE-LIMITATIONS): partition keys in primary/unique constraints.
