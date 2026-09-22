# Semantic Chunking Foundation

Started: 2026-09-22  
Status: Complete

## Objective

Build phase 1 of semantic search: a small, synchronous chunker that accepts a ProseMirror document and a concrete embedding provider. Keep chunks within individual top-level nodes, extract text with `TextBetween`, and retain document-relative source positions.

This plan was developed from the user's prompt and code/API research without reading existing specs or plans. Use this work record as the implementation scope; do not consult other specs or plans.

## Confirmed decisions

- Use a literal character target of `floor(MaxTokens × 0.9)`, without a characters-per-token multiplier.
- Split text ranges when a single text node is too large.
- Implement provider token counting and limits first; defer embedding generation until its first caller exists.
- Prefix new search feature files and classes with `Semantic`.
- Favor minimal, clean product code and a few broad smoke tests.

## Implementation steps

### 1. Add the minimal provider

Create `SemanticEmbeddingProvider` with two inputs: an initialized FastBert tokenizer and `MaxTokens`. Expose `CountTokens(text)`.

- Use FastBertTokenizer 1.2.6.
- Count the complete input, including tokenizer-added special tokens, without padding or silent truncation. FastBert's encoding APIs can truncate, so do not count using a buffer capped at the provider limit.
- Keep tokenizer configuration and token limits together in the provider. The chunker knows nothing about BERT or Nomic.
- No interface, provider registry, generation placeholder, or DI registration is needed yet.

For initial usage and tests, load the tokenizer matching the configured `nomic-embed-text:v1.5` model and use its 8,192-token limit. Bundle its tokenizer JSON at a pinned revision, with attribution, so execution requires no network access.

Verified tokenizer source: [nomic-ai/nomic-embed-text-v1.5 tokenizer JSON](https://huggingface.co/nomic-ai/nomic-embed-text-v1.5/blob/e9b6763023c676ca8431644204f50c2b100d9aab/tokenizer.json). The model repository declares Apache-2.0 licensing. Its tokenizer configuration declares a BERT tokenizer, lowercasing, and a model maximum length of 8,192; the tokenizer adds `[CLS]` and `[SEP]`.

### 2. Implement chunking

Depends on step 1.

Create `SemanticChunker`, accepting the provider, with one operation that takes a document and returns `List<SemanticChunk>`.

1. Visit top-level nodes in document order. Never combine separate top-level nodes.
2. Extract text using `TextBetween` with `"\n"` as the block separator, matching the existing `RunbookService.IndexRunbook` extraction.
3. Aim for `floor(MaxTokens × 0.9)` characters: 7,372 characters with the initial provider.
4. Prefer complete child nodes when choosing a candidate near that target.
5. Count the candidate's actual tokens. Accept counts at or below `MaxTokens`; otherwise remove the last child and recount.
6. If a single child is too large, descend into it and repeat the same procedure.
7. At a text node, take a character-sized prefix and shorten it until the token count fits. Preserve UTF-16 surrogate pairs. Continue from the accepted endpoint.
8. Skip empty or whitespace-only results. Preserve all other extracted text without trimming or normalization.

The character target is a conservative sizing heuristic; the provider's token count is the acceptance rule. Do not add overlap, sentence detection, heading propagation, or a configurable splitting strategy.

If even one Unicode scalar cannot fit within the supplied budget, fail explicitly rather than emit an oversized chunk or loop indefinitely.

### 3. Track source ranges

Implement alongside step 2.

Keep a small `SemanticChunk` record beside the chunker containing `Text`, `From`, `To`, and `TokenCount`.

Use absolute, document-relative ProseMirror `[From, To)` positions. Obtain offsets from node traversal and `NodeSize`; extracted string lengths cannot account for structural positions.

The key invariant is that extracting the recorded range from the original document with the same `TextBetween` settings reproduces `Text`.

These positions identify content within one document snapshot. The caller owns document identity; when persistence arrives, associate chunks with the existing `DocSnapshot` identity, `DocId` plus `Version`. No database model or edit-position mapping belongs in this phase.

### 4. Build one reusable runbook fixture

Can run in parallel with steps 1–3.

Create `SemanticTestDocuments.test.cs` with a clearly named factory for an "API Service Recovery" runbook.

Use the shipped ProseMirror builder syntax and basic-schema-based document model:

- Title and section headings.
- Overview and troubleshooting paragraphs.
- Prerequisites and recovery lists, including a nested list.
- A caution blockquote.
- Diagnostic commands in a code block.
- Inline emphasis, a link, and a hard break.

Use builder position tags at a few meaningful boundaries to verify offsets independently of the chunker. Return a fresh document per call; do not mutate the builder's shared schema.

Keep large synthetic text in the tests that need it rather than bloating the reusable document. No workflow nodes.

### 5. Add a few broad smoke tests

Depends on steps 1–4. Use colocated xUnit tests and the real in-process tokenizer.

1. **Representative runbook:** verify expected text and tagged source ranges, document order, token counts, and separation between top-level nodes.
2. **Small-budget splitting:** exercise nested containers and one oversized paragraph; verify progress, retained text, valid Unicode boundaries, reproducible source ranges, and every chunk fitting the budget.
3. **Empty content:** verify an empty document and textless/whitespace nodes produce no empty chunks.
4. **Provider counting:** verify known token counts including special tokens, and a long input whose reported count exceeds the configured limit, catching accidental truncation.

Use a few table-driven cases where helpful. Avoid snapshotting incidental split locations.

## Relevant files and APIs

New feature files:

- [SemanticEmbeddingProvider.cs](../../../server/src/Search/SemanticEmbeddingProvider.cs) — provider and counting.
- [SemanticChunker.cs](../../../server/src/Search/SemanticChunker.cs) — chunker and chunk record.
- [SemanticTestDocuments.test.cs](../../../server/src/Search/SemanticTestDocuments.test.cs) — reusable runbook.
- [SemanticChunker.test.cs](../../../server/src/Search/SemanticChunker.test.cs) — smoke tests, including provider counting.
- [SemanticNomicTokenizer.json](../../../server/resources/SemanticNomicTokenizer.json) — pinned tokenizer resource, accompanied by attribution/license information.

Existing files to modify:

- [Directory.Packages.props](../../../Directory.Packages.props) — FastBertTokenizer dependency version.
- [StepWise.Server.csproj](../../../server/StepWise.Server.csproj) — dependency and bundled resource declarations. Existing Release exclusions remove `*.test.cs`.

Existing implementation references:

- [RunbookService.cs](../../../server/src/Runbooks/RunbookService.cs) — `IndexRunbook` already uses `TextBetween` for document text extraction.
- [Doc.cs](../../../server/src/Documents/Doc.cs) — `DocSnapshot` uses the composite key `DocId` and `Version`.
- [SearchFeature.cs](../../../server/src/Search/SearchFeature.cs) — existing search feature location; no registration changes needed in this phase.
- [AppHost.cs](../../../StepWise.AppHost/AppHost.cs) — already configures `nomic-embed-text:v1.5`; no AppHost changes needed.

Verified package APIs, available in the server's existing StepWise.ProseMirror 0.1.14 reference:

- `StepWise.Prose.Model.Node`: `TextBetween`, `ForEach`, `Child`, `ChildCount`, `NodeSize`, `Content`, and `IsText`.
- `StepWise.Prose.SchemaBasic.BasicSchema.Schema` is exposed.
- `StepWise.Prose.TestBuilder.Builder`: document, heading, paragraph, list, blockquote, code-block, inline-mark, and hard-break builders. Position tags are exposed through the builder's `Tag()` extension.
- `FastBertTokenizer.BertTokenizer.LoadTokenizerJson(Stream)` loads the bundled tokenizer. `Encode` returns token IDs but can truncate and reuse internal buffers; choose counting and ownership behavior accordingly.

## Verification and completion criteria

Run `dotnet test server/StepWise.Server.csproj -m:1 --filter FullyQualifiedName~Semantic` from the repository root, then a Release build using `-m:1` to check that test fixtures are excluded. Inspect the runbook's chunk text and ranges through test output; no application startup is necessary.

Completion means deterministic, source-traceable, token-budgeted chunks with offline smoke tests passing.

Embedding calls, provider plugins, indexing, persistence, retrieval, APIs, and UI remain outside phase 1.

## Execution tracking

- [x] Provider and pinned tokenizer resource.
- [x] Chunking and source ranges.
- [x] Reusable runbook fixture.
- [x] Smoke tests and Release verification.
- [x] Update this record with results and final status; record lessons and suggested follow-ups in `retro.md`.

Validation:

- `dotnet test server/StepWise.Server.csproj -m:1 --filter FullyQualifiedName~Semantic --logger 'console;verbosity=detailed'` — passed 4/4 tests. Detailed output confirmed ordered, source-reproducible runbook ranges and real token counts; representative ranges included the title at `[1, 21)` and diagnostics at `[605, 674)`.
- `dotnet build server/StepWise.Server.csproj -c Release -m:1` — succeeded with 0 errors. The 18 warnings are pre-existing warnings outside the new Semantic files.
- Verified the tokenizer JSON and NOTICE are copied to `resources/` in Release output and are not embedded in the server assembly.
- Inspected the Release assembly to confirm `SemanticTestDocuments` and `SemanticChunkerTests` were excluded.
- `git diff --check` — passed.
- Bundled tokenizer SHA-256: `d241a60d5e8f04cc1b2b3e9ef7a4921b27bf526d9f6050ab90f9267a1f9e5c66`.

Review: Plan reviewed in the originating chat and handed off for execution at the user's request.

Implementation review: Scope checked against this record. The implementation adds no embedding calls, Ollama integration, persistence, retrieval, UI, APIs, DI registration, or plugin infrastructure.
