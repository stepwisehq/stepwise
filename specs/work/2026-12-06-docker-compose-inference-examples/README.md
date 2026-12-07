# Docker Zoo inference examples

Status: complete.

## Scope

Four directory-based Compose exhibits: no inference, local semantic search only,
full local inference, and OpenRouter assistant with local TEI semantic search.
Every exhibit includes PostgreSQL/pgvector and Grafana LGTM receiving StepWise
logs, metrics, and traces. An unconfigured assistant stays disabled.

Use Rundeck Docker Zoo's exhibit catalog, per-exhibit instructions and environment
templates as inspiration. Each named exhibit must be independently copyable and
customizable, with a full Compose file and no sibling configuration dependencies.
Keep application code, Aspire, the root legacy Compose file, custom
dashboards, and infrastructure telemetry outside scope.

## Phases

1. Research existing configuration and Rundeck examples (complete).
2. Implement shared Compose configuration, exhibits and documentation (complete).
3. Render all configurations and smoke-test the application and telemetry (complete).
4. Independent correctness and quality reviews; resolve findings (complete).
5. Replace shared configuration with self-contained examples at the user's request;
   compare resolved configurations and review the revision (complete).

## Decisions

- Local semantic search uses the existing pinned CPU TEI/Nomic model.
- Full-local assistant matches the existing NVIDIA/vLLM/Qwen AppHost resource.
- OpenRouter handles assistant chat, not embeddings. Its public embedding catalog
  did not list StepWise's required Nomic model when checked on 2026-12-06.
- Normal teardown preserves volumes; destructive reset is a separate operation.
- Permanent tests for Compose plumbing are not warranted; rendering and runtime
  checks provide proportionate validation.
- The OpenRouter environment template derives assistant enablement from its key;
  missing/blank keys leave it off. Explicit `ASSISTANT_ENABLED=false` overrides this.
- The initial implementation used native include path lists. The user subsequently
  chose portability over deduplication: each exhibit now owns its full configuration.
  The old entrypoint remains a local-semantic compatibility alias, not a fifth exhibit.
- LGTM readiness uses the pinned upstream `/tmp/ready` marker before app startup.

## Validation and reviews

Initial three-mode proposal received independent GPT-6.1 Sol correctness and
quality reviews. Subsequent scope refinement added semantic-only mode, exhibit
directories and OpenRouter. Two fresh GPT-6.1 Sol reviewers reviewed the final
implementation. Correctness review found a missing ignore rule for credential
files; added `docker-zoo/.gitignore` and verified it with `git check-ignore`.
Quality review found no actionable issues and supported shared native Compose
configuration rather than duplicated stacks or custom launchers. Bounded follow-up
correctness review passed the credential handling and LGTM readiness changes.

Validation:

- `pnpm run setup`, fresh `dotnet publish ... -m:1 --configuration Release`, and
  `docker build -t stepwise-compose-validation:local .` passed. Publish retained an
  existing non-exhaustive enum switch warning in Core and package-readme warning.
- All four Compose configurations and the compatibility entrypoint rendered.
- Actual copied OpenRouter `.env` checks covered absent/blank key (off), synthetic
  key (on), explicit false with key, shell-key override, and shell-flag override.
- All four exhibits started using a separate `stepwise-zoo-validation` project,
  fresh database, ports 55180/55181, and the fresh application image. No-inference,
  unconfigured OpenRouter, and full-local app requests returned HTTP 200;
  local-semantic startup completed. Current container state was checked after wait.
- Confirmed unconfigured OpenRouter runtime had assistant false and semantic true;
  full-local runtime had both true.
- Confirmed StepWise logs in Loki, HTTP/database traces in Tempo, and .NET memory
  and HTTP metrics in Prometheus with service identity `stepwise`. Grafana health
  returned database OK. LGTM recreation preserved telemetry in its volume.
- TEI returned 768 finite values for a sample embedding request. Local Qwen became
  healthy on the WSL NVIDIA RTX 5070 Ti and returned a valid tool call.
- Model caches were copied into validation-owned volumes to avoid redownloading
  weights or modifying existing developer caches. Cold downloads were not tested.
- No live OpenRouter call, authenticated assistant UI conversation, or end-to-end
  document publication/search test was performed. Provider access requires a real
  key; direct model checks do not establish those application flows.
- Validation containers and volumes are removed after checks. Existing Aspire
  containers and developer volumes are untouched. `git diff --check` passed.

### Self-contained revision

Each named exhibit now contains a full Compose file, environment template, local
credential ignore rule, and detached-copy instructions using an existing image.
Removed the shared configuration and inference overlays. The old top-level command
remains a clearly documented compatibility alias to the local-semantic exhibit.

- Captured resolved configurations before refactoring and compared exact JSON
  equality afterward for all four exhibits and the alias, with both defaults and
  custom image, ports, TEI tag, OpenRouter model/key and assistant flag.
- Copied each exhibit into a temporary directory outside the repository, copied
  its environment template, and verified both configurations still resolve
  identically without sibling files. Initialized temporary Git repositories to
  verify each local ignore rule excludes `.env` independently.
- Two fresh independent GPT-6.1 Sol reviews (correctness and quality/simplicity)
  found no actionable issues in this revision. Intentional duplication matches
  the user's copy-and-customize requirement; no generator was introduced.
- Runtime smoke checks were not repeated because resolved configurations are
  unchanged. The prior runtime evidence and limitations above still apply.
- Final `git diff --check` passed. Temporary checks are not permanent test tooling.

## Published-image default follow-up

At the user's request, all four Compose fallbacks and environment templates now use
`stepwisehq/stepwise:latest`. The guides start with the published image; source builds
are optional and require an explicit `STEPWISE_IMAGE=stepwise` override.

- The publishing workflow updates `latest` on main pushes. Docker Hub's `main` tag
  exists but was last updated in September 2023, so it is not used.
- Verified Docker Hub's current `latest` metadata and pulled digest
  `sha256:aff655bd219dc8c82853cdcd1a24989f5536c4ad212ca1db7f284a3d4fce5c42`.
  The published application image currently targets Linux/amd64.
- Rendered all four exhibits without an environment file, with their templates,
  with shell image overrides, and with temporary `.env` image overrides.
- Started the no-inference exhibit with the actual published default, isolated
  project/data and ports; PostgreSQL and LGTM became healthy and the app returned
  HTTP 200. Validation containers and volumes were removed after the check.
- Two fresh independent GPT-6.1 Sol correctness and quality reviews found no
  actionable issues. No C# changes or permanent tests were needed.

## Sources

- [Rundeck Docker Zoo](https://github.com/rundeck/docker-zoo)
- [Rundeck monitoring example](https://github.com/rundeck/docker-zoo/tree/master/monitoring)
- [Compose include](https://docs.docker.com/reference/compose-file/include/)
- [OpenRouter embedding catalog](https://openrouter.ai/api/v1/embeddings/models)
