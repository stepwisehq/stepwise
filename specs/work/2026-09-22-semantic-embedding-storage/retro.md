# Semantic Embedding Storage Retrospective

## Outcome

The MVP is complete. Publishing now prepares and counts Nomic document inputs locally, creates embeddings through Ollama, and stores one current document-owned indexed-snapshot parent with ordered vector children atomically with publication and FTS indexing. The implementation stayed within scope: it adds no automatic document indexing, backfill, search integration, ANN index, partitioning, provider routing, or background processing.

## What worked well

- Keeping generation at `RunbookService.IndexRunbook` reused the existing lifecycle boundary and made publication, FTS, and semantic persistence share one transaction.
- Keeping the input prefix and model contract in `SemanticEmbeddingProvider` made in-memory chunk budgeting and generation use the same prepared input without persisting an operational token count.
- A parent/child model keeps document, snapshot, and tenant metadata singular while allowing ordered chunk vectors and empty indexed documents.
- Making `Doc` the parent foreign key aligns storage with the content snapshot while leaving the existing runbook FTS hook in control of when indexing occurs.
- Querying tenant metadata from the document in both content and metadata-only indexing paths avoids treating the triggering runbook's denormalized copy as authoritative.
- Three wide integration scenarios found contract issues while covering considerably more behavior than isolated persistence tests would have.

## Lessons

- Model registry labels and manifest parameters are not enough to establish the usable context. For `nomic-embed-text:v1.5`, the manifest advertises `num_ctx 8192`, while the GGUF metadata exposed by `/api/show` sets `nomic-bert.context_length` to 2,048. Direct `truncate: false` probes were the decisive compatibility check.
- The current stable `Pgvector.EntityFrameworkCore` package declares an older minimum EF dependency, but minimum dependency metadata alone did not establish compatibility. Restore, compile, migration application, and vector round-trip against the repository's actual EF/Npgsql 10 stack provided the useful evidence.
- Client-side validation against the fixed configured model dimension is the appropriate MVP boundary now that dimensions are not persisted; fixed-width vector storage, triggers, or duplicated metadata would add complexity before search requires it.
- Injecting failure into the named semantic HTTP client gave the integration suite a narrow way to prove transaction rollback and no-request paths without mocking EF Core or replacing the production service.
- A `Doc` cascade cannot preserve runbook-deletion cleanup because the current runbook delete leaves its document behind. Removing the document-owned parent explicitly in the same `SaveChanges` preserves cleanup atomically without changing document lifecycle.

## Follow-ups

- Revisit the context ceiling only if the exact Ollama artifact changes.
- Separately managed PostgreSQL deployments must provide the `vector` extension before this migration is applied.
- Introducing another model, dimension, or input convention now requires revisiting persisted identity and replacement semantics because the MVP deliberately stores none of them.
- Search integration may selectively duplicate embedding-space or tenant keys onto child rows if partial ANN indexes or tenant partitioning require row-local predicates.
- Revisit runbook-deletion semantics if documents can be shared by multiple product entities; shared ownership is outside this MVP.
- Backfill, semantic querying/ranking, ANN indexes, and partitioning remain intentionally deferred until there is a search workload to measure.
