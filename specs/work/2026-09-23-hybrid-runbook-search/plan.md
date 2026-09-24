# Hybrid Runbook Search MVP

Status: agreed scope, ready for implementation. Planned on 2026-09-23.

## Goal and decisions

Wire the existing stored embeddings into runbook search. Return one ranked list of up to ten unique runbooks by combining full-text search (FTS) with each runbook's nearest semantic chunk.

- Use simple, equal-weight Reciprocal Rank Fusion (RRF).
- Return nearest semantic matches without a similarity cutoff. Unrelated queries may still produce results; this is intentional for the MVP.
- Fall back to FTS when query embedding generation fails or times out.
- Keep the existing endpoint, response format, search dropdown, and navigation.
- Preserve organization-wide search across workspaces and existing authorization.
- Search indexed published content; do not embed or search unpublished draft content. Preserve existing title-search behavior for runbooks without embeddings.
- No backfill. Older runbooks remain keyword-searchable until republished.
- Keep the implementation local and direct: concrete services, existing framework facilities, focused tests, and no new search framework or tuning infrastructure.

## Existing implementation to reuse

- [RunbookService.Search](../../../server/src/Runbooks/RunbookService.cs) authorizes organization access and queries FTS. It currently takes ten matches without relevance ordering. Preserve its English parsing, synonym rewrites, and prefix behavior while adding ranking.
- [RunbookService.IndexRunbook](../../../server/src/Runbooks/RunbookService.cs) creates embeddings atomically with publication and FTS indexing. Its failure behavior must remain unchanged.
- [SemanticEmbeddingProvider](../../../server/src/Search/SemanticEmbeddingProvider.cs) owns Nomic input preparation, token counting, and the fixed model contract: `nomic-embed-text:v1.5`, 768 dimensions, and the verified 2,048-token limit.
- [SemanticEmbeddingClient](../../../server/src/Search/SemanticEmbeddingClient.cs) calls Ollama with truncation disabled and validates response cardinality, dimensions, and finite values.
- [SemanticEmbedding](../../../server/src/Search/SemanticEmbedding.cs) owns document identity, tenant metadata, and indexed snapshot version. [SemanticEmbeddingChunk](../../../server/src/Search/SemanticEmbeddingChunk.cs) stores ordered chunk text, source positions, and vectors.
- [RunbookFtsDto](../../../server/src/Runbooks/RunbookDto.cs) already supplies the identifiers, title, and preview required by the UI.
- [RunbookSearch](../../../ui/src/components/widgets/RunbookSearch/RunbookSearch.tsx) uses React Aria and `useAsyncList`, sanitizes previews, and navigates to the selected runbook. Its abort signal currently does not reach the HTTP request.

## Implementation phases

### 1. Query embeddings and candidates

1. Add query preparation to [SemanticEmbeddingProvider](../../../server/src/Search/SemanticEmbeddingProvider.cs), using `search_query: ` rather than the document prefix. Count the complete prepared input against the existing token budget.
2. Extend [SemanticEmbeddingClient](../../../server/src/Search/SemanticEmbeddingClient.cs) for a single query embedding, sharing transport and validation with document generation. Do not duplicate the HTTP implementation or change publication behavior.
3. Add [RunbookSearchService](../../../server/src/Runbooks/RunbookSearchService.cs) as a concrete scoped service and register it in [RunbooksFeature](../../../server/src/Runbooks/RunbooksFeature.cs). Keep runbook authorization in [RunbookService.Search](../../../server/src/Runbooks/RunbookService.cs), before inference or retrieval, then delegate search to this service.
4. Retrieve up to 50 FTS candidates, ordered by descending PostgreSQL `ts_rank_cd`, then runbook ID. Keep the existing query parsing and rewrite behavior. Handle empty or invalid FTS queries locally so semantic retrieval can still proceed.
5. Retrieve up to 50 semantic runbook candidates using exact cosine distance in PostgreSQL. Join chunks through their embedding's document ID to live runbooks, and restrict both runbooks and embedding parents to the requested organization before selecting candidates. Select each runbook's closest chunk first, breaking chunk ties by ordinal; order distinct runbooks by distance, then runbook ID. Do not take 50 chunks and deduplicate afterward.

FTS retrieval work can proceed alongside query embedding support. Semantic retrieval depends on query embedding support. Use the existing schema and indexes; no migration or ANN index is planned. Keep vector comparisons in PostgreSQL, and do not run simultaneous database operations on the same scoped DbContext.

### 2. Fusion, previews, and fallback

Depends on phase 1.

1. Merge the two bounded lists by runbook ID using equal-weight RRF: each list contributes `1 / (60 + rank)` with one-based ranks; absence contributes zero. Return the top ten by fused score. Break ties by FTS rank, semantic rank, then runbook ID, treating absent ranks as last. A runbook receives at most one contribution from each list, regardless of chunk count.
2. Retain [RunbookFtsDto](../../../server/src/Runbooks/RunbookDto.cs) and the existing endpoint contract. For final results present in FTS, generate the existing highlighted headline. For semantic-only results, return an HTML-encoded excerpt from the winning stored chunk, capped at 300 characters before encoding, with an ellipsis when truncated. Generate FTS headlines only for final results. Do not expose scores or add match badges.
3. Pass request cancellation from [SearchRunbook](../../../server/src/Runbooks/Controller.cs) through the service, database calls, and embedding client. Blank or whitespace-only input returns an empty list without inference. Queries beyond the prepared-input token budget use FTS only.
4. Apply an initial two-second budget to query embedding generation, separate from publication. On embedding transport failure, invalid response, or embedding timeout, return the ranked FTS results. Preserve caller cancellation; it must not become fallback. Do not hide authorization failures or unexpected database errors.
5. Replace the current console query output with a focused fallback log using the repository's `[LoggerMessage]` convention. No new telemetry subsystem or retry policy.

### 3. UI integration and verification

UI work can proceed alongside phases 1 and 2 because the API response stays unchanged. End-to-end verification depends on both backend phases.

1. In [RunbookSearch](../../../ui/src/components/widgets/RunbookSearch/RunbookSearch.tsx), debounce requests by approximately 250 ms while keeping input updates immediate. Use the existing async-list lifecycle, with cancellation of pending work.
2. Forward the async-list abort signal through [RunbookStore.search](../../../ui/src/stores/Runbook.ts) to the generated client's existing `abortSignal` option. Keep keyboard selection, loading states, sanitized previews, and workspace navigation working. Use the existing error presentation for actual request failures.
3. Extend [RunbookSearch stories](../../../ui/src/components/widgets/RunbookSearch/RunbookSearch.stories.tsx) with representative semantic previews and mixed results. Do not redesign the dropdown.
4. Add focused colocated `.test.cs` tests for fusion, deduplication, deterministic ties, and FTS-only results. Add PostgreSQL integration coverage for best-chunk selection, organization isolation, published-versus-draft behavior, absent embeddings, safe previews, fallback, and cancellation. Use controlled nonzero vectors where deterministic ranking is required; do not mock EF Core.
5. Reuse [the integration fixtures](../../../test/src/Integration/WebApplicationFactory.cs) and [semantic indexing test patterns](../../../test/src/Integration/SemanticIndexing.test.cs). Include a real Ollama query/search smoke test. Keep setup small and share meaningful existing helpers rather than copying large fixtures.

## Validation and completion

- Run the focused server tests with `dotnet test server/StepWise.Server.csproj -m:1 --filter "Semantic|RunbookSearchService"` and integration tests with `dotnet test test/StepWise.Server.Test.csproj -m:1 --filter Semantic`. Verify the new coverage is discovered.
- Run `pnpm --dir ui build` and any focused UI tests added for asynchronous behavior.
- Manually check an exact title, identifier, partial word, paraphrase, natural-language question, and unrelated query. Verify useful ordering, a single row per runbook, appropriate previews, keyboard selection, and correct navigation.
- Check rapid typing and clearing the search, plus FTS fallback with Ollama unavailable. Confirm stale requests cannot replace current results.
- Inspect the semantic query with `EXPLAIN ANALYZE` on representative data and note chunk count and observed latency. Keep this a lightweight validation task, not a benchmark project.
- Existing publication/indexing tests must still pass. No changes to the publish transaction, storage ownership, or model contract are needed.
- During implementation, create the normal repository work record under `specs/work/YYYY-MM-DD-hybrid-runbook-search/README.md` using the implementation start date, link this plan, and record validation and completion there. Keep this feature plan as the agreed implementation scope.

## Excluded

Backfill, similarity cutoffs, ANN indexes, partitioning, rerankers, learned weights, ranking configuration UI, query caching, title embeddings, chunk navigation, search-mode controls, provider abstractions, and broad search refactoring.

## Research basis

- [Supabase: Hybrid search](https://supabase.com/docs/guides/ai/hybrid-search) demonstrates PostgreSQL FTS and vector retrieval combined with RRF.
- [Bruch et al.: An Analysis of Fusion Functions for Hybrid Retrieval](https://arxiv.org/abs/2210.11934) compares RRF with weighted score blending. Tuned blending performed better in their experiments; RRF is our simple starting point, not a claim of optimal ranking. The candidate count and fusion constant are initial implementation choices.
- [Nomic model documentation](https://huggingface.co/nomic-ai/nomic-embed-text-v1.5) specifies separate query and document prefixes. Retain this repository's verified Ollama artifact limit rather than substituting the model card's advertised context length.
- [pgvector](https://github.com/pgvector/pgvector#hybrid-search) supports combining vectors with PostgreSQL full-text search; exact nearest-neighbor search is available without an ANN index.
