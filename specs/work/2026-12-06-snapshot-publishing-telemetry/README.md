# Snapshot and publishing telemetry

Started: 2026-12-06
Status: Complete, including explicit phase stops and code-grouping feedback.

## Scope

Extend the existing document commit instrumentation to explicit snapshot requests, direct document publication, and page publication (documents and runbooks). Include automatic snapshot construction as a child span of commit persistence. Page publication traces should expose loading/locks, snapshot work, content validation, optional workflow revision creation, persistence, and search indexing.

The user requested snapshotting, publishing, and adjacent operations through the scoped-mvp skill. This focused MVP is the coordinator's default scope, offered for refinement. Document creation/loading as standalone operations, standalone indexing, search queries, execution, browser timing, dashboards, and alerts are outside this phase.

## Design

- Retain the existing feature-local ActivitySource/Meter pattern; add Pages ownership for page publication and register it explicitly with Server OpenTelemetry.
- Record one duration histogram per service invocation, in seconds, with bounded success/error outcomes. Preserve all return values, exceptions, transaction boundaries, and persistence behavior.
- Use a monotonic clock independently of trace sampling. Record after service-owned transaction cleanup, while the parent activity remains current for exemplars.
- A successful nested snapshot reports completion of that service call, not commitment of the enclosing page publication transaction. Page publication measures its complete service work, including indexing and its own transaction cleanup.
- Automatic snapshot construction is materialization inside commit persistence. Its child span does not claim independently durable storage and has no separate operation histogram.
- Retain existing commit telemetry identities. No document/user identifiers or content in metric labels; no generic telemetry framework or new dependencies.

## Phases

1. Research existing instrumentation and map snapshot/publication callers — complete.
2. Implement feature-owned metrics and diagnostic child spans — complete.
3. Run relevant existing database behavior tests and temporary telemetry probes; remove investigation-only tests — complete.
4. Run two fresh independent GPT-6.1 Sol reviews for correctness and scope/simplicity, resolve findings, and record validation — complete.

## Validation

The existing `PageAuthorizationTests`, `DocHubAuthorizationTests`, `KeywordIndexingTests`, and `DocumentationTests` passed: 32/32 against PostgreSQL. This includes document/runbook publication, publication pinning, commit behavior, indexing without an embedding model, and initialization inside a caller-owned transaction. The build succeeds with existing repository warnings.

A temporary real-database telemetry probe passed, covering snapshot reuse/construction, direct document publication, missing-document failures for both document operations, document/runbook page publication, canceled publication, and the automatic snapshot threshold. It observed 11 duration measurements, one per operation invocation, with matching activity IDs/outcomes, error statuses, and expected child parenting, including the optional workflow span and automatic snapshot construction under commit persistence. The probe was removed afterward. Its first run used an invalid runtime type assertion for the existing C# union result; changing the probe to pattern matching resolved that probe-only failure.

No permanent telemetry tests were added, following the earlier user decision. Whitespace validation passes. New telemetry has been observed through native Activity/Meter listeners against the real database; this phase has not verified delivery through a live Aspire dashboard or exercised a real embedding provider. Existing exporter plumbing is unchanged; Pages source/meter registration and explicit histogram views were reviewed in code.

## Independent review

Two fresh read-only GPT-6.1 Sol reviewers examined the implementation and this work record against the baseline `89eb9f6`, with access to surrounding callers and the same scope/validation brief. The correctness reviewer traced snapshot, publication, workflow, indexing, and transaction boundaries. The scope/simplicity reviewer examined feature ownership, timing lifecycle, outcome state, method boundaries, and test necessity. Both reported no actionable findings. No review-driven production changes were required.

## Finding the telemetry

Documents uses the existing `StepWise.Documents` source/meter:

- `stepwise.document.snapshot.duration`, tagged by `document.snapshot.outcome`.
- `stepwise.document.publish.duration`, tagged by `document.publish.outcome`.
- Both expose `success` and `error`. Their trace parents are `document.snapshot` and `document.publish`, with `.load`, optional `.construct`, and `.persist` children. `document.snapshot.created` is a trace-only boolean for completed snapshot materialization; it does not guarantee eventual transaction commitment.
- Automatic snapshot materialization appears as `document.commit.snapshot.construct` beneath `document.commit.persist`. Its duration remains included in the existing commit total.

Pages uses `StepWise.Pages`: `stepwise.page.publish.duration`, tagged by `page.publish.outcome` (`success` or `error`). The `page.publish` parent includes `.load`, a nested `document.snapshot`, `.validate`, optional `.workflow`, `.persist`, `.index`, and `.commit`. Workflow compilation/revision creation and search indexing have separate trace spans; their duration is included in the publication histogram.

All duration values are seconds, with the same explicit buckets as commit timing: 0.005, 0.01, 0.025, 0.05, 0.1, 0.25, 0.5, 1, 2.5, 5, and 10 seconds, plus overflow. Filter `success` for successful operation latency; exceptions, including cancellation and validation failures, use `error`. These are service measurements; endpoint authorization and response serialization remain outside their boundaries. A success indicates completion of this service call; callers that own a surrounding transaction can still roll back afterward.

## Implementation-quality feedback

User feedback challenged passing instrumentation names into a separate core method, the method split itself, independent timing, and span prefixes. The user also asked whether review instructions adequately assess elegant simplicity, minimal changes, and implementation quality.

Snapshot capture and page publication now retain their complete operation in the original public methods. The extra core helpers and their operation-name/Activity parameters are removed. An explicit transaction scope inside the existing telemetry `try` lets cleanup finish before the success outcome is assigned; the outer `finally` records while the parent activity is still current. Persistence and phase ordering are unchanged. Existing commit implementation is unchanged.

Independent monotonic timing remains necessary for histograms when no activity is created. Inspection of the installed runtime through dotnet-inspect confirms activity creation can return null without listeners or when sampling declines it, and `Activity.Stop` finalizes duration and restores the previous current activity. Reading Activity duration would therefore tie metrics to tracing and stopping first would lose the current parent context used for exemplars. Child spans use Activity's own timing.

The `document.` and `page.` span prefixes remain consistent with the existing `document.commit` name and distinguish publishing operations in a mixed trace. They are application naming conventions, not an OTel requirement. Operation names remain local to instrumentation calls.

The personal scoped-mvp skill was strengthened at the user's existing skill location. Its quality reviewer must compare the implementation with its baseline, challenge added indirection, parameters, state and movement, and consider a concrete simpler alternative. Passing tests and scope alignment are explicitly insufficient evidence of implementation quality. The instruction avoids quotas, code golf, and mandatory abstraction, and asks for a short explanation of the main simplification considered. Skill validation passes. This personal skill edit is outside the repository diff.

Follow-up validation: the same 32 existing PostgreSQL integration tests pass after the refactor; whitespace validation passes. The original temporary telemetry probe was not rerun. Two fresh read-only GPT-6.1 Sol reviewers examined the bounded feedback changes and updated review instructions; neither reported actionable findings. The quality reviewer explicitly considered removing the local transaction block, but found that doing so would assign success before implicit disposal and could mislabel a disposal failure. The small remaining nesting cost preserves the requested timing boundary without another helper or instrumentation abstraction.

Further scope-syntax feedback: removed redundant braces from the single-statement snapshot load and page indexing scopes. The terminal snapshot persistence and page transaction-commit phases now use modern `using var` declarations, whose enclosing transaction-body boundary already matches the desired activity lifetime. Earlier multi-statement phases retain explicit blocks so their activities end before the next phase. Server build and whitespace checks pass; two independent reviewers checked these bounded lifetime changes with no findings. The existing behavior suite was not rerun for this syntax-only cleanup.

### Explicit phase boundaries

The user's subsequent preference supersedes the earlier choice of explicit phase blocks: use `using var` declarations and call `Stop()` at each boundary before the next phase. Snapshot loading and page loading, validation, persistence, and indexing now follow this pattern. Declarations retain exception-safe disposal; explicit stopping restores the parent activity before subsequent work starts. Terminal phases and phases within existing business conditionals use their natural scope. The transaction block still ensures disposal precedes a success outcome; existing commit instrumentation is unchanged.

Blank lines group each phase's start, work, and stop, and separate preparation, snapshot capture, validation, workflow creation, persistence, indexing, and completion. Locals that were hoisted only to cross telemetry blocks now stay with their assignments.

Validation passed: 32 existing PostgreSQL integration tests plus a temporary real-database probe (33/33). The probe checked sibling phase ordering/nonoverlap for document/runbook publishing, restoration of the parent activity, one completion notification per span, six metric-to-parent correlations, and cleanup after missing-document and canceled-publication failures. The probe was removed afterward; no permanent tests were added. Two fresh independent GPT-6.1 Sol reviews found no actionable correctness or implementation-quality issues in the bounded changes. The remaining transaction blocks retain disposal-before-success semantics; phase-only nesting was removed as requested.

At the user's request, the repository's `AGENTS.md` now explicitly requires blank lines between logical sections while keeping tightly related statements together. The rule lives under Coding Conventions → Consistency & Clarity so future work need not infer it from neighboring code.

## GPT-6 Astra review

At the user's request, reran full implementation reviews using two fresh read-only `gpt-6-astra` agents with `reasoning_effort: high` explicitly supplied. Both received the same scope, user preferences, baseline (`89eb9f6`), and validation facts, without earlier reviewer conclusions. They reviewed correctness and implementation quality/simplicity separately, including relevant callers and framework boundaries.

Neither found actionable issues or recommended production changes. The quality reviewer considered replacing the explicit transaction blocks with declarations in the surrounding `try`; preserving correct cleanup-failure outcomes would then require an extra catch/reset path or manual disposal. It judged the existing scope clearer and found no benefit in generic timing infrastructure. The correctness reviewer confirmed ordering, transaction ownership, phase parenting, error outcomes, bounded labels, and provider registration.

These were source reviews. No tests were rerun or production code changed; the previously recorded validation and live-exporter/embedding-provider limitations remain applicable.
