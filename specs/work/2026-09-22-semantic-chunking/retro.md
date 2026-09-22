# Semantic Chunking Foundation Retro

## What worked

- Keeping tokenizer loading and the 8,192-token model limit in `SemanticEmbeddingProvider` made the chunker independent of BERT and Nomic details.
- Keeping deployable data under `server/resources` and bundling that directory by convention avoids a project-file entry for each future resource type.
- Builder position tags gave an independent check that the chunk ranges use ProseMirror structural positions rather than extracted string lengths.
- A real small-budget provider exercised the same tokenizer path as production while forcing descent through lists, paragraphs, text nodes, and a surrogate pair.

## Lessons

- FastBert's span encoder always closes a full buffer with `[SEP]`, so a returned count equal to buffer capacity is ambiguous. Retrying with a larger buffer until the count is below capacity provides an exact count without padding or silent truncation.
- `TextBetween` inserts block separators based on the selected structural range. Each chunk therefore records the exact range used for extraction and is verified by extracting that range again with the same settings.
- Basic-schema hard breaks have no default leaf text, matching the existing runbook extraction behavior. The fixture still covers the node without inventing different extraction semantics.

## Suggested follow-ups

- When embedding generation gets its first caller, keep it on this concrete provider and add only the API needed by that caller.
- When chunks are persisted, associate them with the existing `DocSnapshot` identity (`DocId`, `Version`) without changing these snapshot-relative source positions.
