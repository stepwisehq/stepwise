# Hybrid runbook search

Started: 2026-09-23  
Status: Complete

## Objective

Implement the agreed [Hybrid Runbook Search MVP](./plan.md): combine ranked full-text candidates with each runbook's nearest semantic chunk using equal-weight reciprocal rank fusion, then return ten unique runbooks through the existing API and UI.

## Scope

- Prepare and generate query embeddings through the existing Nomic/Ollama pipeline with a two-second query-only timeout.
- Retrieve up to 50 ranked FTS candidates and 50 exact cosine-distance semantic candidates, choosing each runbook's best chunk before applying the candidate limit.
- Fuse candidates with RRF using `k = 60`, deterministic ties, semantic-only safe previews, and FTS fallback.
- Preserve authorization, publication/indexing behavior, endpoint and DTO shapes, and organization-wide search.
- Forward browser cancellation and debounce UI requests by about 250 ms.
- Add focused fusion/provider tests and PostgreSQL/Ollama integration coverage.

## Execution tracking

- [x] Confirm existing authorization, indexing, persistence, API, UI, and test-fixture boundaries.
- [x] Verify installed pgvector and Npgsql ranking APIs.
- [x] Add query embedding preparation and shared embedding-client transport.
- [x] Add exact semantic retrieval, ranked FTS retrieval, fusion, previews, and fallback.
- [x] Wire API cancellation and UI debounce/cancellation.
- [x] Complete focused tests and integration coverage.
- [x] Run server, integration, UI, and repository validation.
- [x] Record final results and limitations; mark complete.

## Validation

- `dotnet test server/StepWise.Server.csproj -m:1 --filter "Semantic|RunbookSearchService" --no-build --no-restore` — passed 10/10 focused tests. Coverage includes query preparation, RRF overlap and deduplication, deterministic FTS preference on equal single-list scores, the ten-result limit, FTS-only ordering, safe preview encoding, open-circuit fallback classification, and the existing chunking/indexing unit coverage.
- `dotnet test test/StepWise.Server.Test.csproj -m:1 --filter Semantic --no-restore` — passed 6/6 PostgreSQL/Ollama integration tests. The new scenarios cover exact best-chunk selection, unique results, organization isolation, published content remaining searchable instead of a later draft, safe semantic previews, runbooks without embeddings, transport failure fallback, query timeout fallback, caller cancellation, and a real Ollama query/search smoke path. Existing publication replacement, preservation, cleanup, and rollback tests remain green.
- `pnpm --dir ui build` — succeeded. TypeScript accepted the debounced async-list lifecycle and generated-client `abortSignal` option; Vite completed the production build. Existing sourcemap and large-chunk warnings remain.
- `dotnet build server/StepWise.Server.csproj -c Release -m:1 --no-restore` after restoring the existing `linux-x64` target — succeeded with 0 errors. The 18 warnings are pre-existing warnings outside the hybrid-search changes.
- `EXPLAIN (ANALYZE, BUFFERS)` on the exact lateral best-chunk query — three controlled chunks, 0.056 ms execution time in the integration fixture. This only verifies query shape on small representative data; it is not a production benchmark.
- `git diff --check` — passed.

Review follow-up:

- Query embedding now treats Polly execution rejections, including an open circuit, as expected embedding unavailability and returns the already-ranked FTS results. The catch remains scoped to inference; caller cancellation and database failures still propagate.
- The integration suite no longer carries an independent hand-written copy of the semantic retrieval SQL. The one-time `EXPLAIN ANALYZE` result remains recorded here as validation, while endpoint assertions continue to exercise the production EF query.
- The concrete orchestration service and its tests now live with the Runbooks feature as `RunbookSearchService`; the Search feature retains only embedding, chunking, and shared search infrastructure.

The automated API scenarios exercised an exact title through FTS fallback and an unrelated semantic-only query with deterministic controlled vectors. The full browser-only manual query matrix and keyboard/navigation walkthrough were not repeated in a running application; the existing UI contract and selection/navigation code were unchanged, and the UI build plus cancellation wiring passed.

## Result

- Query inputs use the Nomic `search_query: ` prefix and the complete prepared input is checked against the existing 2,048-token budget.
- Ranked FTS and exact cosine-distance semantic retrieval each produce at most 50 candidates. Semantic retrieval selects one nearest chunk per runbook before applying the limit.
- Equal-weight RRF (`k = 60`) returns at most ten unique runbooks with deterministic ties. Final FTS matches receive generated headlines; semantic-only matches receive a 300-character, HTML-encoded winning-chunk excerpt.
- Query inference has a separate two-second budget. Expected embedding failures and timeouts log a focused warning and return FTS; request cancellation still propagates.
- The search UI debounces by 250 ms, cancels superseded HTTP requests, and retains the existing response, rendering, selection, and navigation behavior.

## Remaining limitations

The agreed MVP limitations remain: no backfill, similarity cutoff, ANN index, tuning/configuration infrastructure, reranker, query cache, or title embeddings. Older runbooks stay keyword-searchable until republished, and unrelated queries can intentionally return nearest semantic matches.

## Review

Scope is constrained to the agreed plan. No backfill, similarity cutoff, ANN index, tuning infrastructure, or publication-path redesign is included.
