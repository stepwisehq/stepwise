# Retrospective

## What worked

- Keeping Nomic-specific preparation in `NomicEmbeddingProfile` made the transport replacement local: AppHost hosting, client registration, generation, and failure classification changed without touching ranking or stored-vector shape.
- Sharing one TEI resource declaration between the AppHost and Aspire test fixture prevented image, revision, cache, health, and truncation settings from drifting.
- Testing the real SDK response contract caught two assumptions early: the adapter may request base64 embeddings, and it does not reorder response items by the OpenAI `index` field.
- A 33-chunk publication test with lightweight tokenizer inputs exercised the second HTTP batch without making the CPU test unnecessarily expensive.

## Lessons

- A model revision and a generally compatible server image are not enough; the exact pair must start together. Nomic's standardized 2026 config exposed parser bugs in TEI releases before 1.9.4.
- Presence-only CLI booleans vary by TEI release. `AUTO_TRUNCATE=false` is explicit and validated in startup logs without relying on ambiguous command-line switch behavior.
- MEAI adapters can intentionally simplify provider responses and discard ordering metadata. When persistence depends on positional correspondence, verify adapter behavior with an adversarial response instead of relying on the upstream wire contract.
- Prefer consuming the SDK's indexed result directly when an adapter discards a correctness-critical field. Recovering it through response rewriting adds unnecessary layers; built-in keyed HTTP registration also removes custom disposal plumbing.
- SDK deserialization is not complete application-contract validation: OpenAI 2.12.0 defaults missing indexes to zero and can throw non-JSON exceptions for malformed JSON shapes. Keep the small presence/permutation checks and exception normalization at the inference boundary, tested through production DI and the real SDK.
- The Nomic revision currently falls back from ORT to Candle on CPU because the ORT parser sees a duplicated `hidden_size` alias. TEI handles this automatically, but logs and warm-up time should be checked when the image or model revision changes.

## Follow-ups

- Revalidate startup, the over-limit rejection test, and semantic retrieval before changing either the TEI digest or Nomic revision.
- If a later TEI release loads this model through ORT, compare CPU startup and inference time before changing the pinned image; correctness tests should remain the release gate.
