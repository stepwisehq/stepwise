# TEI embeddings through the OpenAI-compatible API

Started: 2026-09-29  
Status: Complete (including review corrections)

## Objective

Replace Ollama with Hugging Face Text Embeddings Inference (TEI) for semantic-search embeddings. Use the official OpenAI .NET SDK, retaining the search-facing service for batching and vector validation. Review feedback supersedes the original MEAI-adapter decision: consume the concrete SDK results directly so response indexes are retained without transport rewriting.

## Decisions and scope

- Use CPU hosting for development and integration tests.
- Keep Nomic v1.5, 768-dimensional vectors, and the existing 2,048-token application budget, including prefixes and tokenizer special tokens.
- Keep Nomic input preparation in the existing model-specific provider. Documents use `search_document: ` and queries use `search_query: `. Callers continue using the existing preparation flow; do not introduce a second prefixing layer.
- Use TEI's `/v1/embeddings` endpoint. The OpenAI client does not infer query/document intent or add model-specific prefixes. This endpoint has no per-request prompt-selection field, so leave TEI default prompt injection unset.
- Explicitly disable server-side automatic truncation. The OpenAI-compatible request cannot express the existing Ollama `truncate: false` option.
- Preserve publication atomicity, source positions, tenant isolation, hybrid ranking, full-text fallback, the two-second query inference budget, and caller cancellation.
- No database/schema migrations, backfills, existing-vector conversion, automatic data deletion, or compatibility benchmark against old Ollama vectors. Existing-vector compatibility is not established by this change.
- No model change, longer-context chunking, GPU deployment, UI changes, reranking, provider selection framework, or new custom client interface.
- Generic transport means reusable OpenAI-compatible endpoint access. It does not make arbitrary models interchangeable with Nomic's tokenizer, preparation, or stored vector space.

## Existing architecture to preserve

- [AddStepWiseSearch](../../../server/src/Search/SearchFeature.cs) owns feature DI and embedding endpoint configuration; follow [server feature conventions](../../server-feature-conventions.md).
- [NomicEmbeddingProfile](../../../server/src/Search/NomicEmbeddingProfile.cs) owns Nomic preparation, token counting, dimensions, and token budget. [SemanticChunker](../../../server/src/Search/SemanticChunker.cs) consumes this contract.
- [OpenAiEmbeddingClient](../../../server/src/Search/OpenAiEmbeddingClient.cs) exposes shared document/query generation and validates vectors.
- [RunbookService.IndexRunbook](../../../server/src/Runbooks/RunbookService.cs) generates embeddings before replacing the persisted index within the publication flow.
- [RunbookSearchService](../../../server/src/Search/RunbookSearchService.cs) owns the query deadline and narrowly scoped inference-failure fallback.
- [ServiceDefaults](../../../StepWise.ServiceDefaults/Extensions.cs) adds HTTP resilience globally. [SemanticWebApplicationFactory](../../../test/src/Integration/WebApplicationFactory.cs) injects failures and delays through the embedding client's named HTTP pipeline.

## Implemented dependencies and runtime

- TEI image: `ghcr.io/huggingface/text-embeddings-inference`, selected by the `Tei:Version` AppHost setting (currently 1.9.4) and the host architecture: `cpu-<version>` on amd64, `cpu-arm64-<version>` on arm64. Originally pinned by OCI index digest `sha256:2538ea1c9640d3763b15af668039d24172d063b42337b0c27796fc2be180c78d` (amd64 only); tags replaced the digest so upgrades are configuration-only and arm64 hosts run natively. The arm64 build returns the same vectors (cosine 1.000000 against the amd64 ONNX pipeline).
- Model: `nomic-ai/nomic-embed-text-v1.5` at revision `e9b6763023c676ca8431644204f50c2b100d9aab`.
- TEI settings: CPU, model cache mounted at `/data`, HTTP port 80, `MAX_CLIENT_BATCH_SIZE=32`, `MAX_BATCH_TOKENS=8192`, `AUTO_TRUNCATE=false`, `/health` readiness, and no default prompt or prompt name.
- Application package: `OpenAI` 2.12.0. The initial `Microsoft.Extensions.AI.OpenAI` 10.8.0 dependency was removed during review; other existing MEAI usage is unchanged.
- Connection contract: `Endpoint=<dynamic Aspire HTTP endpoint>/v1;Model=nomic-ai/nomic-embed-text-v1.5`; `ApiKey` remains optional and local unauthenticated TEI uses a nonsecret placeholder SDK credential.
- Runtime observation: TEI 1.9.4 loads this revision successfully and reports an 8,192-token request maximum. Its ORT backend rejects a duplicated `hidden_size` alias in the standardized Nomic config, then automatically and successfully falls back to the Candle CPU backend. Candle limits internal inference batches to four requests while the HTTP client batch limit remains 32.

## Implementation phases

### 1. TEI hosting

Can proceed in parallel with phase 2 after agreeing on the connection contract below.

- Replace the Ollama/model resources in [AppHost.cs](../../../StepWise.AppHost/AppHost.cs) with an official TEI CPU container, preserving the logical `feature-embeddings` resource identity.
- Select a supported stable CPU image, validate its startup flags, and pin the validated digest. Record the exact image and runtime settings here during implementation.
- Serve `nomic-ai/nomic-embed-text-v1.5` at revision `e9b6763023c676ca8431644204f50c2b100d9aab`, matching [the bundled tokenizer provenance](../../../server/resources/SemanticNomicTokenizer.NOTICE).
- Use a fixed TEI cache volume mounted at the image's model-cache location. Leave existing Ollama volumes untouched.
- Configure the HTTP endpoint, `/health` readiness check, and server `WaitFor` relationship so model loading completes before application startup.
- Explicitly disable automatic truncation using the selected image's supported configuration; set the maximum client batch size to 32. Keep default prompt and prompt-name settings unset. Use the model's pooling configuration and full output dimensions.
- Keep inference batch-token capacity sufficient for the model's declared maximum input length; the application's 2,048-token budget is separate from TEI's model limit.
- Preserve `ConnectionStrings:feature-embeddings`. Its `Endpoint` is the complete API base URL ending in `/v1`; `Model` is the served Hugging Face model ID; `ApiKey` is optional. Supply the dynamically assigned endpoint through Aspire rather than assuming a fixed port.

Verification: the container becomes healthy, the resource exposes the expected endpoint/model configuration, and the real SDK smoke test in phase 5 succeeds.

### 2. Standard client registration

Can proceed in parallel with phase 1.

- Add the official `OpenAI` package reference in [StepWise.Server.csproj](../../../server/StepWise.Server.csproj), with its stable version managed in [Directory.Packages.props](../../../Directory.Packages.props). Verify APIs against the selected version with the repository's dotnet-inspect skill.
- In [SearchFeature.cs](../../../server/src/Search/SearchFeature.cs), register the concrete SDK `EmbeddingClient` using the configured API base URL, model, and optional credential.
- Use a nonsecret placeholder credential for unauthenticated local TEI. All requests target the configured TEI endpoint; no OpenAI account or cloud service is needed.
- Use `HttpClientPipelineTransport` backed by the existing named factory HTTP client. Retain the existing HTTP client name so telemetry, resilience, service discovery, and test fault injection remain effective.
- Disable SDK retries with `ClientRetryPolicy(0)`, leaving the existing HTTP resilience layer responsible for retry behavior. Do not change shared ServiceDefaults for this feature.
- Use the named client's built-in `AddAsKeyed(ServiceLifetime.Transient)` registration so DI owns the factory-created HTTP client. Retain transient SDK and search-facing clients; no custom disposal wrapper, factory, or interface.

Verification: configured requests reach `/v1/embeddings`, use the expected model, and pass through the named HTTP pipeline.

### 3. Generation and failure behavior

Depends on phase 2.

- Inject the SDK `EmbeddingClient` into [OpenAiEmbeddingClient.cs](../../../server/src/Search/OpenAiEmbeddingClient.cs), retaining the document/query methods and empty-input behavior. Remove Ollama HTTP serialization and request/response records.
- Generate document embeddings in sequential batches of at most 32. Sort SDK results by `Index` and require an exact zero-based permutation. Check index presence in the raw response because the SDK defaults an omitted index to zero. Decode vectors with the SDK's `ToFloats()`.
- Retain response cardinality, 768-dimensional shape, and finite-value validation. Leave outgoing dimensions unset; validate full model output locally.
- Pass cancellation through every call. A failed later batch must fail the whole operation before index replacement; do not persist partial batches.
- Update the Nomic model identifier in [NomicEmbeddingProfile.cs](../../../server/src/Search/NomicEmbeddingProfile.cs). Retain the tokenizer, prefixes, 2,048-token budget, and existing caller preparation flow.
- Extend [RunbookSearchService.ShouldFallBackToFullText](../../../server/src/Search/RunbookSearchService.cs) for `System.ClientModel.ClientResultException` from SDK HTTP failures. Keep existing transport/validation/resilience handling and the narrow inference boundary.
- Preserve the linked two-second query timeout. Caller cancellation and database errors must still propagate. Publication failures must still roll back publication and both indexes.

Verification: focused client and fallback tests pass without changing ranking, schema, or publication semantics.

### 4. Fixtures, configuration, and cleanup

Depends on the contracts from phases 1–3.

- Replace `SemanticAspireOllama` in [WebApplicationFactory.cs](../../../test/src/Integration/WebApplicationFactory.cs) with TEI hosting using the same image/model/settings. Reuse a small hosting declaration if needed to avoid duplicating the complete resource configuration.
- Retain randomized test ports, the existing model-readiness timeout, disposal behavior, and a persistent test cache. Preserve the named-client failure/delay/cancellation handler.
- Update fixture default unreachable-endpoint configuration and [appsettings.Development.json](../../../server/appsettings.Development.json) to the API-base-URL/model contract.
- Remove `CommunityToolkit.Aspire.Hosting.Ollama` from [StepWise.AppHost.csproj](../../../StepWise.AppHost/StepWise.AppHost.csproj), [StepWise.Server.Test.csproj](../../../test/StepWise.Server.Test.csproj), and central package management.
- Update [the repository README](../../../README.md) for TEI startup, local endpoint configuration, and integration-test model downloads. Historical work records remain historical; do not rewrite them to erase Ollama references.

### 5. Validation and review

Depends on phases 1–4. Add tests alongside changed behavior while implementing earlier phases.

Automated coverage:

- Add colocated `.test.cs` coverage for empty input, multi-batch generation, input/vector ordering, invalid cardinality/dimensions/nonfinite values, cancellation, and later-batch failure. Use minimal fake generators or HTTP handlers appropriate to the boundary being tested.
- Exercise the actual SDK-to-TEI request/response encoding. Do not assume numeric-array encoding; the SDK may request base64 embeddings.
- Verify prepared inputs near the 2,048-token application limit work and tokenizer counting remains consistent with TEI for representative inputs.
- Verify requests beyond TEI's actual model limit fail without silent truncation. This is distinct from the lower application chunking budget.
- Reuse [SemanticIndexing.test.cs](../../../test/src/Integration/SemanticIndexing.test.cs) for ordered persistence, source positions, replacement, tenant isolation, empty documents, cleanup, publication rollback, real semantic retrieval, HTTP failure fallback, timeout fallback, and caller cancellation.
- Include a failure after at least one successful document batch and verify no partial publication/index replacement.

Commands, from the repository root:

1. `dotnet restore StepWise.sln -m:1`
2. `dotnet test server/StepWise.Server.csproj -m:1 --configuration Debug --no-restore --filter 'FullyQualifiedName~Semantic|FullyQualifiedName~RunbookSearchService'`
3. `dotnet test test/StepWise.Server.Test.csproj -m:1 --configuration Debug --no-restore --filter FullyQualifiedName~SemanticIndexing`
4. `dotnet test StepWise.sln -m:1 --configuration Debug --no-restore`
5. `dotnet build server/StepWise.Server.csproj -m:1 -c Release`
6. `git diff --check`

Runtime validation:

- Follow the Aspire skills, including API documentation lookup before unfamiliar AppHost edits.
- Start with `aspire start --apphost StepWise.AppHost/StepWise.AppHost.csproj --isolated --non-interactive`.
- Use `aspire wait` for `feature-embeddings` and `server`, targeting the same AppHost with noninteractive flags; inspect resource state and logs through Aspire.
- Publish representative runbooks and search them. Confirm a normal query actually uses semantic retrieval rather than silently falling back to full-text search.
- Record results and any material limitations here. Review the final diff against scope and existing failure guarantees. Add lessons/follow-ups in a neighboring `retro.md` when implementation is complete.

## Execution tracking

- [x] Replace Aspire hosting and verify TEI configuration.
- [x] Register OpenAI SDK transport through the named HTTP client.
- [x] Implement batching and preserve validation/fallback semantics.
- [x] Update integration fixtures, configuration, packages, and documentation.
- [x] Complete focused and repository validation plus Aspire smoke testing.
- [x] Review changes, record validation and retrospective, and mark complete.

## Initial validation and review record

Completed on 2026-09-29.

Implementation results:

- Replaced the Ollama AppHost/test resources and package references with the shared TEI container declaration while leaving existing Ollama volumes untouched.
- Registered the official OpenAI SDK through `AsIEmbeddingGenerator()` over `HttpClientPipelineTransport` backed by the existing `semantic-embeddings` named client. SDK retries are disabled with `ClientRetryPolicy(0)`; transient ownership disposes the adapter and factory-created `HttpClient`.
- Kept Nomic document/query prefixing and the 2,048-token application budget in `NomicEmbeddingProfile`, changed only the served model identifier, and left requested dimensions unset.
- Added sequential 32-input batching, cardinality/dimension/finite validation, cancellation propagation, and a narrow OpenAI response-index ordering handler. The MEAI 10.8.0 adapter preserves response-array order but drops the OpenAI index, so the named pipeline sorts successful embedding response items by `index` before adapter materialization.
- Extended full-text fallback only for `ClientResultException`; the linked two-second query timeout and caller-cancellation distinction remain unchanged.
- Added coverage for empty input, batching and ordering, invalid results, cancellation, later-batch failure, zero SDK retries, base64/float-compatible SDK encoding, tokenizer agreement, over-limit rejection, and publication rollback after one successful batch.
- No migration, model snapshot, backfill, existing-data deletion, or compatibility conversion was added.

Validation results:

1. `dotnet restore StepWise.sln -m:1` — passed.
2. `dotnet test server/StepWise.Server.csproj -m:1 --configuration Debug --no-restore --filter 'FullyQualifiedName~Semantic|FullyQualifiedName~RunbookSearchService'` — passed, 21 tests.
3. `dotnet test test/StepWise.Server.Test.csproj -m:1 --configuration Debug --no-restore --filter FullyQualifiedName~SemanticIndexing` — passed, 9 tests against real TEI.
4. `dotnet test StepWise.sln -m:1 --configuration Debug --no-restore` — passed: 89 tests passed, 3 existing tests skipped; the prose assembly has no discovered tests.
5. `dotnet build server/StepWise.Server.csproj -m:1 -c Release` — passed with 17 existing warnings and no errors.
6. `git diff --check` — passed.
7. `aspire start --apphost StepWise.AppHost/StepWise.AppHost.csproj --isolated --non-interactive`, followed by `aspire wait feature-embeddings` and `aspire wait server` — both resources healthy. TEI logs confirmed the pinned revision, no server prompt, mean pooling from the model configuration, 768-dimensional output, 8,192-token server limit, client batch limit 32, and automatic truncation disabled.
8. The Aspire-backed semantic integration fixture published representative runbooks, persisted ordered/traceable vectors, performed real semantic retrieval, verified tokenizer usage, rejected an input beyond 8,192 tokens without truncation, exercised HTTP failure/timeout fallback and caller cancellation, and proved a failed second document batch leaves publication, FTS, and embeddings unchanged.

Final review findings:

- Scope and data guarantees are preserved. Embeddings are fully generated before replacement, so later-batch failure cannot publish partial vectors.
- The OpenAI SDK response-index behavior required an explicit transport correction; the added contract test uses a deliberately reversed response and proves output follows `index`.
- TEI 1.9.2 and 1.8.3 cannot parse the selected April 2026 Nomic revision (`duplicate field max_position_embeddings`). Stable TEI 1.9.4 contains the required parser fix and is therefore the validated pinned choice.
- No unresolved blockers remain. The Candle fallback and its internal four-request batch cap are recorded runtime characteristics, not correctness failures.

## Review follow-up

The initial review conclusion above was superseded by five attached review comments. Changes:

- Removed the response-rewriting handler, adapter-disposal wrapper, and MEAI OpenAI package. The SDK handles request serialization and float/base64 decoding; the application validates cardinality, indexed correspondence, dimensions, and finite values.
- Use built-in keyed named HTTP registration for DI-owned disposal. The SDK itself does not own/dispose the supplied `HttpClient`; no custom ownership type is necessary.
- Normalize SDK malformed-shape exceptions at the inference boundary to `InvalidDataException`, preserving full-text fallback without broadly swallowing service/database errors.
- Reject missing (including singleton), duplicate, negative, out-of-range, noninteger, and nonnumeric indexes. A raw presence check is necessary because OpenAI 2.12.0 defaults a missing index to zero.
- Renamed the concrete application client to `OpenAiEmbeddingClient` and Nomic preparation/tokenization configuration to `NomicEmbeddingProfile`; no provider abstraction added.
- Corrected the non-Aspire Bash example to use `dotnet user-secrets set`.
- Added production-DI HTTP contract tests, keyed-client disposal coverage, and an API-level malformed-success fallback regression test.

Post-review validation:

- Focused server tests passed (34).
- `dotnet test StepWise.sln -m:1 --configuration Debug --verbosity quiet` — passed: server 75 passed / 3 existing skips, integration 24 passed (including 10 real-TEI semantic cases), core 4 passed. Total: 103 passed / 3 skipped; prose has no discovered tests.
- `dotnet build server/StepWise.Server.csproj -m:1 --configuration Release --verbosity quiet` — passed with 17 existing warnings. An initial `--no-restore` attempt lacked the Release-specific `linux-x64` assets; rerunning with restore succeeded.
- `git diff --check` — passed.
- `aspire start --apphost StepWise.AppHost/StepWise.AppHost.csproj --isolated --non-interactive`, then targeted `aspire wait` for `feature-embeddings` and `server` — both healthy; `aspire describe` also confirmed UI/database health. Stopped only this worktree's AppHost after validation. The separate pre-existing AppHost was not touched.
- The corrected Bash documentation snippet passes `bash -n`; the existing project already has a `UserSecretsId`. No user secrets were changed during validation.
- Naming follow-up: shortened the client name to `OpenAiEmbeddingClient` at the user's request, updating its files, callers, tests, and work-record links. All 23 client tests pass after the rename; no behavior changed.

Review outcome: all five requested corrections are implemented. No schema, stored data, ranking, prefix, token-budget, timeout, or cancellation changes. The direct SDK choice deliberately supersedes the original MEAI-adapter plan. Evidence for the remaining index-presence check is the [pinned SDK deserializer](https://github.com/openai/openai-dotnet/blob/6450c84ae936944613b1844d725466c9b450fa77/OpenAI/src/Generated/Models/Embeddings/OpenAIEmbedding.Serialization.cs), which initializes `index` to its default before reading optional JSON properties.

## References

- [TEI quick tour and OpenAI-compatible API](https://huggingface.co/docs/text-embeddings-inference/quick_tour)
- [TEI API schema](https://huggingface.github.io/text-embeddings-inference/)
- [TEI CLI configuration](https://huggingface.co/docs/text-embeddings-inference/cli_arguments)
- [TEI supported models and hardware](https://huggingface.co/docs/text-embeddings-inference/supported_models)
- [Nomic v1.5 model and task-prefix requirements](https://huggingface.co/nomic-ai/nomic-embed-text-v1.5)
- [Existing hybrid-search work record](../2026-09-23-hybrid-runbook-search/README.md)
- [Existing embedding-storage work record](../2026-09-22-semantic-embedding-storage/README.md)
