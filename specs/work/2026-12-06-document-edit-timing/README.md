# Document edit timing

Started: 2026-12-06
Status: Complete, including feedback follow-up.

## Scope

Measure Server processing duration for each document commit batch with an OpenTelemetry histogram and a corresponding trace span. Include transaction acquisition, lock waits, loading, applying/rebasing edits, validation, snapshot work, and persistence. Distinguish saved commits, duplicate submissions, rejected content, and unexpected failures using bounded outcome tags. Replace the existing ad hoc console stopwatch output with load, apply, and persist child spans.

This is save-batch processing, not time composing edits or browser round-trip latency. Authorization and SignalR broadcast dispatch are outside the service measurement. Do not add browser instrumentation, document/user identifiers as metric labels, or per-phase histograms.

## Plan

1. Inspect the edit pipeline and existing integration fixtures.
2. Add feature-owned histogram/activity instrumentation and register it with Server OTel.
3. Test actual save, resubmission, and rejected-save behavior through the existing PostgreSQL integration fixture.
4. Independently review correctness and scope/simplicity, validate, and document how to find the metric in Aspire.

## Validation and review

- Focused new telemetry integration test passed; full `DocHubAuthorizationTests` class passed 13/13 against the existing PostgreSQL fixture.
- The new test exercises an actual saved edit, duplicate resubmission, rejected workflow content, and unexpected missing-document failure. It checks one duration and completed activity per attempt, bounded outcome tags, and unchanged persistence behavior.
- Isolated Aspire run became healthy. A development login created a disposable document; a real SignalR text edit and duplicate submission were both acknowledged.
- Aspire dashboard displayed `stepwise.document.commit.duration` under `StepWise.Documents`, including `document.commit.outcome` filter values `saved` and `duplicate`.
- The histogram table contained populated P50/P90/P99 values and two trace exemplars. The isolated validation AppHost was stopped afterward.
- Aspire traces contained matching `document.commit` spans for saved and duplicate attempts (57 ms and 5 ms in the single smoke run; these are validation observations, not performance benchmarks).
- Independent read-only GPT-6.1 Sol correctness and scope/simplicity reviews found no production issues. A documentation label mismatch was corrected to the actual `document.commit.outcome` tag.
- Diff whitespace validation passes with the repository's existing CRLF file accounted for.

## Implementation

`DocumentTelemetry` owns a single activity source and duration histogram. Server telemetry explicitly subscribes to its source/meter and configures seconds buckets at 5, 10, 25, 50, 100, 250, and 500 milliseconds, then 1, 2.5, 5, and 10 seconds (with the implicit overflow bucket). The timer starts before the database transaction and records in `finally`, including transaction disposal. Persistence and SignalR behavior remain unchanged; the feedback follow-up below refines the internal result contract.

The metric tag is `document.commit.outcome`. Filter `saved` for successful save latency; duplicate retries and failed attempts should not be combined with successful saves when comparing percentiles.

## Implementation-quality follow-up

User feedback identified loose string outcome modeling and asked whether Activity could own duration measurement. Re-examination confirmed an enum is appropriate for the four payload-free outcomes. Stable exported labels should be mapped at the telemetry boundary. The original temporary `rejected` state around validation made the control flow harder to understand and has been removed.

Retain independent monotonic elapsed-time measurement: an Activity may not exist without listeners or when sampling declines it, and its duration is not finalized until it ends. Recording before Activity disposal preserves the current span for OTel metric exemplars. This behavior was verified against the installed .NET runtime and OpenTelemetry sources with dotnet-inspect.

The follow-up independent review explicitly examines state modeling, framework ownership, unnecessary bookkeeping, and the separation between persistence and telemetry. A successful behavior test alone is not evidence that the implementation is the clearest available design.

Validation and follow-up review: complete. `DocHubAuthorizationTests` passed 13/13 after the refactor. Two fresh read-only GPT-6.1 Sol reviewers examined correctness and implementation quality with the explicit criteria above and found no further issues.

`DocumentCommitOutcome` models the four states. A feature-local recording method maps them to stable labels and records metrics while the activity is current. `CommitCore` returns its result only after transaction cleanup finishes; the outer method owns timing and maps the result to a telemetry outcome. Rejected content returns a result that the hub translates into its transport error. Unexpected failures retain the Error outcome. No additional timing abstraction, exception hierarchy, or test fixture was introduced. The prior live Aspire validation remains applicable to the unchanged metric/source identities and export wiring; this refactor was validated through the existing real-database tests.

## Result and phase-span feedback

The user clarified that the validation helper should retain the name `ValidateDocumentContent`, suggested a native C# union for results, and requested tracing spans in place of the former detailed console timings.

Use a document-specific commit result with saved, duplicate, and rejected cases. Saved and duplicate cases carry their commit; rejection carries its reason. The hub translates rejection into the existing SignalR error, removing exception-message matching from the service and hub. Unexpected failures still propagate as exceptions. No generic result framework or dependency is needed.

The parent `document.commit` span contains `document.commit.load`, `document.commit.apply`, and `document.commit.persist`. Early returns emit only the phases reached. Phase durations use Activity's own timing; the total histogram retains its independent clock. Transaction acquisition/disposal are included in the parent, outside the child phase spans.

Validation: all 18 selected integration tests passed (13 `DocHubAuthorizationTests`, 5 `DocumentationTests`). Coverage includes typed saved/duplicate/rejected results, unchanged save/reload and hub rejection behavior, one total measurement per attempt, and phase ordering/parenting/lifetimes on each exit path. Diff whitespace validation passed.

Two fresh independent read-only GPT-6.1 Sol reviewers checked correctness and scope/simplicity/implementation quality. Neither found production issues. Both identified a stale description of the previous rejection exception contract in this record, which was corrected. New child spans were validated through the real-database integration fixture; the earlier Aspire validation covered the unchanged parent/histogram and exporter wiring.

## Final test scope

Following user review, removed the telemetry-specific integration test and both telemetry startup tests. Test counts above record validation performed during implementation; these checks are not retained as permanent regression tests. Existing document persistence, save/reload, authorization, and SignalR behavior tests remain unchanged (17 relevant integration tests passed in the final 18-test run). Aspire smoke validation provides evidence for telemetry delivery. This cleanup changes no production behavior; no additional build or app restart was needed.
