# Hybrid runbook search retrospective

## What worked

- Keeping authorization in `RunbookService` and retrieval/fusion in one concrete scoped search service preserved the existing ownership boundary without adding a framework.
- Keeping `RunbookSearchService` with the Runbooks feature makes its runbook ranking, preview, DTO, and cross-retrieval orchestration ownership explicit while leaving embedding infrastructure in Search.
- The existing embedding provider and client needed only query preparation plus a shared single/batch transport path; document publication behavior stayed unchanged.
- A correlated top-one chunk query translated to PostgreSQL `LATERAL`, making the “best chunk before candidate limit” rule explicit while retaining exact vector search.
- Controlled vectors derived from a real Ollama query embedding made semantic ordering deterministic without mocking EF Core or the embedding model.
- The existing semantic integration fixture supported publication regression tests and the query/search smoke test in one collection.

## Lessons

- The configured HTTP client includes standard resilience handling. The query-owned linked cancellation token correctly bounds the whole call, including retry delays, while the publication path keeps its prior behavior.
- Standard resilience can reject before transport when its circuit is open. Treating `ExecutionRejectedException` as query embedding unavailability preserves FTS fallback across those expected resilience states without widening the database-error boundary.
- Headline generation must happen after fusion to avoid work for candidates that are not returned. PostgreSQL still owns headline generation for final FTS matches.
- Passing the async-list abort signal into the generated Azure client prevents stale requests from completing after newer input; checking it only after a request was insufficient.
- The small `EXPLAIN ANALYZE` fixture confirmed the intended nested lateral query and primary-key chunk lookup, but its latency is not evidence for production scale.
- Performance validation SQL should not be retained as a second implementation of a production EF query. Keep permanent tests on observable endpoint behavior and capture production SQL separately when repeating plan analysis.

## Suggested follow-ups

- Evaluate relevance and exact-query latency with representative production-sized data before considering any of the deliberately excluded tuning or indexing work.
- Run the browser query matrix and keyboard/navigation walkthrough when a representative local dataset is available.
