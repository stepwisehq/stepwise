# Retrospective

- Document edits are saved as commit batches over SignalR; HTTP request durations alone do not describe each save.
- The previous console stopwatch started after transaction acquisition and omitted early returns and failures. A single `finally` measurement covers all attempts and includes lock/transaction waits.
- Histogram boundaries must match the unit: second-valued save durations need millisecond-scale buckets to expose common latency differences. Bounded outcome tags separate saved edits from duplicates and failures without per-document metric cardinality.
- Keep permanent tests focused on product behavior. Telemetry listener assertions were useful during investigation but did not justify ongoing maintenance here; they were removed after user review. Existing persistence and hub tests remain, with exporter delivery checked through Aspire.

The requested phase spans now distinguish load, apply, and persistence work. Browser acknowledgement latency remains outside this measurement.

## Review quality

- The first simplicity review did not challenge stringly typed state or temporary outcome mutation. User feedback surfaced those design issues despite passing behavior checks.
- Review briefs should explicitly examine state modeling, ownership of lifecycle/timing, unnecessary bookkeeping, and whether method boundaries express coherent responsibilities. Testing correctness and checking scope are necessary but do not substitute for these questions.
- Framework ownership needs evidence: Activity owns span duration, while a histogram must remain usable independently of tracing. Retaining a monotonic timer is justified here and recording before Activity disposal preserves trace exemplars.
- Expected rejection belongs in the commit result, with the hub owning its transport error representation. A feature-specific native union can remove exception-message matching without introducing a reusable result framework.

- The reviews overvalued telemetry-specific coverage. A concrete failure that a test could catch is not sufficient justification by itself; weigh its product impact and maintenance cost against existing tests and direct smoke validation. The two startup tests and telemetry integration test were removed.
