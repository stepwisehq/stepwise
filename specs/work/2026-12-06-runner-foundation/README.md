# Runner foundation MVP

Status: implemented, ownership revision validated and reviewed
Started: 2026-12-06
Finalized: 2026-12-07
Initial implementation: 2026-12-07 (reopened after architecture review)
Revision completed: 2026-12-07
Compute admission simplified: 2026-12-08

## Ownership revision

The user clarified that Jobs is a lower-level service modeled on SQS semantics, intended for higher-level consumers. It remains a separate feature. Orchestration must use its service contract, not directly query or mutate its tables; any missing flexibility or semantic change must be discussed. The shared DbContext permits transaction composition, not shared ownership of queue policy. Moving Jobs entity configuration into its feature is a straightforward placement correction and does not itself require redesigning the queue.

The initial implementation and test results below are historical, not approval of the current architecture. Subsequent independent Astra reviews identified compute-contract coupling, unconditional report retries with continuing renewal, blocking candidate selection, overly broad renewal queries, plugin disposal ownership, unrelated migration cleanup, and a production-path test gap. User feedback additionally identified the Jobs feature boundary violation. These were addressed in the ownership revision and final review below; the earlier completion assessment was superseded.

The revision restores queue-owned operations and the original report-driven workflow integration. The user confirmed that jobs remain reserved through execution and are closed through Jobs when Orchestration commits completion. Orchestration creates and closes jobs from the tick report, and Runner calls Orchestration rather than Jobs. The acknowledgement-on-dispatch alternative is not being pursued.

Concrete contract review (GPT-6.2 Astra, high) chose short committed queue receives followed by a run-locked activation transaction with receipt-fenced renewal. This avoids holding a queue lock while acquiring a run lock; a crash before durable activation leaves work safely redeliverable. The activating receipt value is retained as the durable attempt token; redelivery never overwrites it. Renewals use narrow ownership projections, not workflow graph loading. Completion, receipt-fenced acknowledgement, report-driven scheduling, and workflow changes commit together.

User feedback clarified receipt-bearing authority and the absence of any live deployment. Git history confirms checkout originally accepted a caller reservation, then changed to a fresh per-checkout reservation retained as TaskStep.Token. The revision keeps that token and AttemptStatus, removes the added RunnerId/QueueJobId/QueueReceiptId fields, and uses the Jobs-owned exact receipt check for preparation, duplicate delivery handling, and reconciliation. Consumer identity is not a second authority or persisted task field. Legacy migration repair SQL and its test have been removed; schema migrations remain.

Feedback also replaces global-qualified task-result types with the StepWise.Execution namespace and avoids command-name collisions by naming Run's failure members ErrorCode/MarkFailed. The updated implementation passed the final validation and review recorded below.

The compute contract carries only an opaque assignment ticket and exposes driver-owned stoppage/completion. A small Runner-local pending handoff binds a one-use ticket to its claim and reporting authority; it is not a pending-result queue or transport registry. The executor explicitly disposes its plugin after reporting and before the driver disposes the scope and the plugin’s injected dependencies. Definitive report failures end hosting/renewal rather than occupying capacity forever; identifiable transient failures retry the same result.
The scoped-MVP skill now assigns correctness, simplicity/quality, and architecture to three independent reviewers, with architecture using GPT-6.2 Astra at high reasoning and fresh contract-stage/final-integrated review for foundation work.

Bounded review of the skill update, schema-neutral Jobs mapping relocation, and this ownership proposal completed with independent correctness/quality reviewers (GPT-6.1 Sol) and architecture (GPT-6.2 Astra, high). No defects were found in those edits. Server build passed with 18 existing warnings and no errors; skill validation and whitespace checks passed. This is not a fresh approval of the runtime implementation below.

A read-only receipt observation does not independently authorize a later completion: conditional live acknowledgement is the commit fence. Expired receipt authority cannot be renewed or reused. Terminal duplicate reports remain acknowledgeable from Orchestration's durable evidence after the job has been removed.

## Scope and decisions

Build a working InProc execution foundation, keeping orchestration and Runner in Server and the shared executor in Core. The user endorsed this scope and emphasized solid primitives, clear ownership, and architecture that can evolve without speculative framework machinery.

Accepted refinement: task results reach Runner through a shared host-side reporting contract, independently of compute-driver observations. Core fetches its assignment and submits its result through host-supplied execution services; drivers do not implement backend-specific task-result protocols. The local host is a small in-process adapter, not a new executable/project.

Future requirement raised by the user: executor/plugin-originated keepalive signals must allow Runner to detect unresponsive tasks and request termination. Preserve this ownership distinction now; heartbeat messages, watchdog enforcement, and force-kill escalation are not added to this MVP without a scope decision.

A working TaskHost, its remote protocol/authentication, external compute drivers, deployment-wide capacity, plugin distribution, progress streaming, retry policies, full attempt history, and execution-management UI are excluded. Do not create or rename an executable merely to represent the future TaskHost. Core's existing persistence dependencies do not require a new library; execution must not use them.

Agreed recovery policy: ambiguous execution loss records an infrastructure outcome and fails the task/run without automatic replay. This does not establish whether an external side effect occurred. The user finalized the scope and plan, including this policy, on 2026-12-07. Future retries remain explicit orchestration policy, outside this MVP.

## Baseline evidence and reuse

- The former MonitorLoop checked out work, established author identity, rendered input, invoked a plugin, and applied its result in one long-lived scope. [RunnerService](../../../StepWise.Server/src/Runner/RunnerService.cs) now coordinates those responsibilities across their owners.
- The former [JobService](../../../StepWise.Server/src/Jobs/JobService.cs) checkout used reservation tokens and a 30-second visibility deadline, but expiry permitted another checkout without ownership-fenced renewal. Jobs owns receipt operations; [TaskAttemptService](../../../StepWise.Server/src/Orchestration/TaskAttemptService.cs) composes them with execution policy.
- [OrchestrationService](../../../StepWise.Server/src/Orchestration/OrchestrationService.cs) previously copied the reservation onto the task step. Completion locked the run but lacked terminal and duplicate guards; the new attempt service owns acceptance.
- [TaskStep](../../../StepWise.Server/src/Orchestration/Run/Steps/Task.cs) already retains the current token, raw output, and error information. Reuse this terminal evidence rather than introduce an event store.
- [Core task contracts](../../../StepWise.Core/tasks/src/Base.cs) supplied the registry, activation, input context, and result contract. This implementation adds plugin cancellation and explicit attempt identity.
- The existing external Runner and compute experiments are not a working remote execution path. Preserve unrelated experiments unless removal is needed for the replaced production path.

## Primitives and ownership

Names below are proposed implementation names, not commitments to one file or interface per concept.

| Primitive | Meaning | Owner |
| --- | --- | --- |
| Task | Logical work for a workflow step | Orchestration |
| Attempt | One authorized execution of that work | Orchestration |
| Durable attempt token | Original receipt retained on the task step, private to orchestration/Runner | Orchestration |
| Assignment ticket | One-use local bootstrap capability; also the executor/plugin-facing attempt ID | Runner |
| Task lease | Time-bounded receipt authority used for one task attempt | Jobs owns receipt/visibility; Orchestration applies execution policy; Runner requests renewal |
| Worker concurrency | Fixed number of workers, each awaiting execution and cleanup before claiming more work | Runner |
| Prepared attempt | Attempt/task IDs, plugin name, rendered JSON input | Core contract, prepared by Server |
| Execution assignment | Opaque assignment ticket only; no input, actor identity, or receipt | Runner |
| Execution handle | Cancellation request, compute termination/failure, and cleanup completion; no task-result payload | Compute driver |
| Task report | Attempt ID and concrete executor result, delivered with acknowledgement | Execution host via shared reporting contract |
| Compute observation | Launch failure, execution termination, or cleanup failure; not proof of task success | Compute driver |
| Attempt outcome | Accepted task result or reconciled infrastructure loss/failure | Runner coordinates; orchestration commits |

Use separate logical task and attempt IDs. TaskContext previously received the reservation token as TaskId; TaskId now identifies the logical task and the new AttemptId carries the execution identity. No new retry execution is implemented in this MVP.

## Contracts

### Core executor

`TaskExecutor.ExecuteAsync(cancellationToken)` obtains its prepared assignment through constructor-injected `ITaskExecutionServices`, activates the plugin, submits the final result through the same bound services, then disposes the plugin. Its plugin lifetime is local to the method; cleanup precedes host scope/dependency disposal. The host uses DI activation with an immutable execution-specific adapter rather than a mutable scoped context.

The two-method contract is `GetAssignmentAsync(cancellationToken)` and `SubmitResultAsync(result)`. It is bound to one execution. Core knows no workflow entities, EF context, receipt, driver, transport, authentication, or retry policy. Assignment retrieval returns an owned JSON input and execution-facing identity. The local adapter replaces the durable receipt-backed attempt token with the opaque ticket before returning it to Core or a plugin.

Cancellation is checked before and after fetch and propagated through plugin execution. Once a result is produced, submission is independent of execution cancellation. Fetch/authentication failures become preparation failures; ordinary plugin activation/execution failures become task failures. Submission errors are never caught as plugin failures or turned into a second result. Plugin cleanup runs even if submission fails.

### Execution host and shared services

Runner claims work and renews its lease, then binds the claim to a fresh opaque ticket in the existing in-memory handoff map. The driver receives only the ticket. ExecutionHost consumes that ticket once and DI-constructs the bound adapter and executor. Unknown/replayed tickets do not execute plugins. Runner removes any unused ticket after dispatch finishes; an accepted host retains the immutable binding without another registry or durable store.

The local adapter fetches prepared input through orchestration in a fresh persistence scope and establishes author identity before execution. Result submission uses the existing Runner result handler and orchestration commit path. The adapter retries identifiable transient delivery errors for the same result while authority remains; it does not retry execution. Renewal can extend that authority window. A terminal renewal retains the last confirmed window for lost acknowledgement; definitive reporting failure ends renewal. No new fixed delivery deadline is introduced.

A future standalone host supplies a remote implementation of the same services interface. Its bootstrap contains a ticket and connection/authentication information, not the task payload. Remote credentials, transport, and restart/reconnect semantics remain deferred; the one-use InProc lookup is not claimed as a remote protocol.

Execution lifetime includes reporting and plugin/scope cleanup. The driver signals completion only after that entire lifetime ends, keeping the Runner worker occupied without a detached reporting queue or extra capacity reservation.

### Future task liveness, distinct from lease ownership

Runner lease renewal proves coordination ownership, not plugin responsiveness. A responsive runner can indefinitely renew ownership of a stuck plugin; this MVP must not claim stuck-task detection from its lease mechanism.

The future signal path is plugin -> Core execution context -> host reporting adapter -> Runner. When implemented, the executor would expose a host-supplied heartbeat callback/sink to plugins; it remains transport-agnostic and does not acquire knowledge of Runner or its database. No placeholder heartbeat methods, event bus, or generalized telemetry protocol are required now. The reporting boundary must remain usable while execution is in progress, not be defined as something available only after a driver exits.

A task heartbeat is distinct from host/process health and from business progress. An independent timer in the host or executor only proves that timer is running; it must not reset a plugin-responsiveness deadline if the plugin itself is stuck. Script plugins must choose a real signal from the script or meaningful observed activity rather than assume process existence or silence proves health/failure. Some tasks legitimately wait quietly, so heartbeat expectations must be explicit per task/plugin, not imposed universally.

Future timeout policy should distinguish a maximum execution duration from an optional heartbeat deadline. Runner monitors those deadlines and requests cancellation through the compute driver; timeout decisions and durable outcomes remain orchestration-owned and fenced against late reports. An isolated process/container driver may escalate to force termination after a grace period. InProc cannot safely force-kill arbitrary .NET plugin code: uncooperative work keeps its scope/capacity until it exits or the entire process ends. Heartbeats must be attempt-scoped, reject obsolete ownership, and never reopen a terminal attempt. None of this supplies an exactly-once side-effect guarantee.

### Compute driver

Introduce one `IComputeDriver` in Server. Accepted control direction: Runner requests task stoppage through the compute driver; the driver owns environment-specific cancellation/termination, while orchestration owns durable stop/timeout decisions. Host-to-Runner reporting does not replace this control path. Its initial contract supports these operations:

1. Start one assignment directly through the driver; return an execution handle.
2. Request cancellation through the handle.
3. Await handle completion, including host reporting and scope cleanup.

Compute-capacity reservations were removed at the user's request on 2026-12-08. Runner's fixed worker set is the sole admission bound; each worker awaits its execution before claiming again. Drivers do not separately reserve or limit capacity. Jobs receipts and orchestration lease semantics are unchanged.

Keep the concrete InProc machinery together. Before dispatch acceptance, failure guarantees nothing started. Once accepted, a returned handle represents execution and cleanup, including eventual launch/execution failure. InProc can enforce this local handoff; uncertain remote provisioning semantics are deferred until an external driver exists.

Concurrency is per Runner/server process. Default maximum concurrency is one, configurable to a positive integer. Multiple server replicas multiply concurrency; the database still prevents them from claiming the same work. Driver-specific capacity admission can be added when there is a concrete need.

Runner correlates reports and compute observations by attempt ID. A result can commit before compute cleanup ends; this ends lease renewal, not the worker's execution lifetime. Conversely, compute termination without a committed report is not success and must not immediately overwrite a report that is still being delivered. Once compute termination is observed without a committed outcome, stop extending that attempt's lease and allow delivery within the remaining confirmed lease window; expiry reconciliation decides loss. Known pre-execution launch failure can be committed immediately. A committed task result cannot be changed by a later exit/cleanup observation; log infrastructure cleanup failures separately.

### Orchestration operations

Keep these as concrete feature-owned service methods rather than a new repository abstraction:

- Claim one eligible task using its checkout receipt and return its assignment identity.
- Prepare its input using the pinned workflow definition and current Server rendering semantics, outside a long-held database transaction.
- Renew the current attempt's lease conditionally on the original attempt token, active state, and unexpired receipt ownership.
- Commit an outcome, returning `Accepted`, `AlreadyCommitted`, or `Rejected`.
- Reconcile expired active attempts into lost outcomes.

All mutation paths use fresh short-lived persistence scopes. In particular, completion must not reuse entities tracked before execution began. The plugin execution scope remains alive independently.

## Durable model and locking

Extend the existing mechanism; do not introduce a second lease authority:

- Job retains the current receipt and visibility deadline. No runner-instance field is needed for receipt-bearing authority.
- TaskStep retains its existing attempt token and terminal data, with a minimal current-attempt status: none, active, succeeded, failed, cancelled, or lost. Active covers preparation, launch, execution, and pending result delivery; it does not assert that the plugin definitely started.
- Queue receive commits a receipt first. Activation then conditionally renews it and records the active task token atomically. Only never-activated eligible tasks may execute. Expired queue messages can be received again, but Orchestration records a prior active attempt as lost rather than executing it again.
- Terminal acceptance stores the current attempt's outcome and workflow transition and removes the queue job in the same transaction. The task step retains enough identity/status/error/output for duplicate delivery after job deletion.
- No append-only attempt history, durable capacity reservations, or duplicate copy of the lease on TaskStep is needed now.

Scheduling must save the run/step and its queued job in one transaction, including direct execution creation. Queue keys need not be unique; duplicate deliveries must not restart or invalidate a still-owned attempt. Lifecycle calls carry organization, run, step, and original attempt token and validate their relationships; the portable executor need not carry all persistence lookup fields.

Every task claim/completion/stop/reconciliation path must validate the run is running and the task is its current eligible step where applicable. Duplicate recognition for an already committed matching attempt happens before eligibility checks: a retried delivery must still be acknowledged after workflow advancement. A conflicting or late result never overwrites the recorded terminal outcome; acknowledgement is not permission to alter it.

Terminal-run guards must also cover existing resume/stop entry points that could otherwise mutate or advance a terminal run. Keep this a bounded invariant fix, not a redesign of human-input handling. Stop on an already terminal run must preserve its outcome.

Use a consistent run-before-job lock order for mutations that touch both, replacing the current checkout-first flow as necessary. Candidate discovery is not authorization: recheck eligibility and ownership under the transaction locks. Use database time for lease comparisons/updates. Renewal and result acceptance cannot resurrect expired ownership. Competing stop, completion, and expiry operations serialize against the same run/attempt state.

Use EF schema migrations and feature-owned mapping in the shared DbContext. The user confirmed there are no live deployments; do not add legacy-data repair or mixed-version rollout machinery.

## Lifecycle

1. An available Runner worker claims work; if none is eligible, it waits until the next poll.
2. Claim commits attempt identity and ownership. Preparation runs under a renewable lease; no plugin executes before the claim is durably confirmed.
3. Runner launches with a one-use ticket. The host-bound executor fetches prepared input through orchestration with current authority validation before plugin activation. Stop can race with dispatch: cancellation is cooperative, not a guarantee that no external action begins.
4. Runner renews while preparing/executing and while an obtained outcome awaits persistence. A failed renewal request can be retried only within the last confirmed lease window. Explicit ownership rejection, or reaching that deadline without renewal confirmation, stops dispatch/result authority and requests cancellation.
5. Core submits the result through its bound services adapter to Runner's result handler, which calls orchestration. The driver is not in the result-data path.
6. The local services adapter retries the same report until acknowledged, rejected, or delivery authority expires. A commit whose acknowledgement was lost is retried with the same attempt ID; the plugin is never rerun for result delivery. A renewal response that finds an already-terminal attempt prompts result acknowledgement lookup/retry, not an assumption that all terminal states mean failure.
7. Orchestration atomically records an accepted outcome and advances/fails the workflow. Once committed, the attempt is terminal and no longer requires lease renewal. Duplicate acknowledgement remains available after job deletion or lease expiry; fresh result acceptance does not.
8. The driver signals compute completion only after the host and its scope cleanup finish; the Runner worker can then claim more work. For InProc this handle is the single local completion join: host lifetime already encloses reporting resolution, so no second completion task or pending-result registry is needed. Size the worker set to configured InProc concurrency; no separate result queue is needed. Uncooperative plugin work still occupies its slot after orchestration has invalidated it. Independent exit/report arrival ordering remains a requirement for future remote hosting.

### Failure and shutdown rules

| Event | Required behavior |
| --- | --- |
| Assignment fetch/rendering fails inside the accepted host | Submit a named preparation failure through bound execution services; return the worker to polling after host cleanup |
| Author identity setup fails inside the accepted host | Report a preparation failure through the host path; keep the worker occupied until normal host/scope cleanup |
| Driver cannot launch, known not started | Commit a named infrastructure launch failure; return the worker to polling |
| Plugin returns failure or throws | Commit a task failure; no automatic execution retry |
| Result persistence temporarily fails | Host retries only delivery through the shared reporter while ownership remains valid |
| Compute terminates without a committed report | Stop extending the lease; allow in-flight reporting until its existing deadline, then reconcile as lost if still unresolved |
| Report commits before compute finishes | Stop renewing the terminal attempt, but keep compute capacity until cleanup ends |
| Workflow output rendering/advancement fails deterministically | Preserve the executor outcome and fail the workflow with a distinct engine error; never rerun the plugin |
| Process dies or active lease expires | Reconciler commits lost/infrastructure outcome; no automatic replay |
| Workflow stop wins the transaction race | Record cancellation/invalidation, remove eligible queue work, reject later execution results, request cancellation |
| Plugin ignores cancellation | Keep its scope and capacity until it exits; InProc cannot forcibly terminate it |
| Host shutdown | Stop new claims; request cancellation; drain execution and outcome delivery within the host shutdown budget; unresolved work is recovered by lease expiry |

Reconciliation runs periodically and after startup, including when all compute slots are occupied. It does not require free compute capacity. An expired lease proves loss of authority, not physical termination; a partitioned process may still be executing side effects. No exactly-once side-effect guarantee is claimed.

Cross-replica stop reaches an active runner through its next renewal response; a same-process notification may reduce latency but is not the correctness mechanism. Preserve existing workflow stop status semantics rather than expanding the workflow state model in this change.

Failed/lost attempts bypass success-output rendering. For successful execution followed by a deterministic workflow transformation/advancement error, discard partial advancement before persisting the original attempt result together with a workflow failure. Use a fresh unit of work after rollback and revalidate ownership/terminal state; a competing stop must still win if already committed. Do not classify transient database failures as workflow-definition errors. This avoids a poison result that repeatedly fails to commit and later appears merely lost. Keep execution success separate from workflow success; existing task output plus attempt status and workflow error fields should carry the evidence without a second result store.

Proposed initial timings: retain a 30-second lease and renew every 10 seconds; poll/reconcile approximately once per second. Treat these as implementation defaults to validate, not public protocol guarantees. Test time-dependent behavior using controlled time where practical.

## Implementation phases

1. **Shared execution boundary:** consolidate result/context semantics, introduce prepared input, executor, and a small host-side reporting contract; implement local host and reporting adapter; add plugin cancellation and per-attempt scope ownership. Keep current author/plugin/rendering behavior intact except for explicitly agreed failure semantics.
2. **Durable ownership:** migration, atomic claim, conditional renewal, terminal acceptance, stop fencing, expired-attempt reconciliation. Integrate all production call paths; do not leave the old checkout path able to redispatch active attempts.
3. **Runner and InProc integration:** replace MonitorLoop's direct plugin invocation, introduce the shared result handler, keep compute handles result-free, implement bounded worker concurrency, bounded host delivery, shutdown behavior, and structured lifecycle logs with stable attempt/task/run IDs. Feature composition stays explicit.
4. **Validation and handoff:** targeted PostgreSQL and execution tests, normal workflow smoke check, update feature guidance, independent correctness and simplicity reviews, record outcomes and limitations here.

These are implementation sequencing units, not independently deployable lifecycle guarantees. Do not ship partial wiring that leaves two production task consumers active.

## Validation plan

Use existing test infrastructure and keep tests near the owned behavior. PostgreSQL is required for lock/transaction semantics, not mocked EF or an in-memory substitute.

- Concurrent claims cannot execute the same attempt twice; a long-running task survives multiple renewal periods without re-checkout and respects configured local capacity.
- Completion racing with stop/expiry cannot resurrect a terminal run; duplicate result delivery advances the workflow once, including acknowledgement loss after commit.
- A performed action followed by result-persistence failure retries delivery without executing that action again.
- Report-before-cleanup retains capacity; termination-before-report does not fabricate success or overwrite an in-flight accepted result. Exercise acknowledgement loss together with a terminal renewal response without replay.
- Restart/expiry reconciliation produces a durable lost outcome, leaves never-claimed work runnable, and does not replay expired active attempts.
- Cancellation reaches the built-in plugin; an uncooperative test plugin retains its execution scope and capacity until it exits.
- Launch/preparation failures return the worker to polling and persist a meaningful failure.
- A task failure bypasses success-output expressions; a successful task followed by invalid workflow output transformation preserves its result and fails the run without replay or partial next-task scheduling.

Consolidate overlapping scenarios. Adapt useful existing shutdown coverage; avoid registration, DTO roundtrip, and configuration-mirroring tests. Build affected projects with `dotnet ... -m:1`, run focused tests, and smoke the real HTTP task through the normal workflow path. No separate TaskHost integration test is required because that execution mode is excluded.

## Review and validation record

Planning and implementation are complete. The user explicitly authorized implementation after finalizing scope. All four implementation phases are complete; no TaskHost executable, network API, external driver, heartbeat enforcement, or automatic replay was introduced.

### Implementation and validation

- Shared execution: [TaskExecutor](../../../StepWise.Core/Execution/TaskExecutor.cs), owned input, explicit logical/attempt IDs, consolidated results, and plugin cancellation. Core executes without orchestration persistence access.
- Durable ownership: [TaskAttemptService](../../../StepWise.Server/src/Orchestration/TaskAttemptService.cs), migration, atomic initial scheduling, terminal stop guards, duplicate acknowledgement, expired-attempt loss, and deterministic engine-failure preservation. Legacy checkout and completion paths are removed.
- Hosting: [Runner](../../../StepWise.Server/src/Runner/README.md), atomic per-process capacity, driver-owned scope and stoppage, shared host reporting, fresh persistence scopes, and independent reconciliation. Reporting authority is required explicitly; it is separate from executor cancellation.
- Earlier, two independent read-only GPT-6.1 Sol implementation reviews completed; these did not establish acceptance of the later integrated architecture. Correctness review found a fixed report timeout that could expire while renewal still maintained ownership; delivery now follows Runner's authority token, including the last acknowledgement window after terminal renewal. The reviewer rechecked the affected path and confirmed resolution. Simplicity review accepted the bounded-worker/host-lifetime design, requested regression coverage for delivery authority and terminal renewal, and identified stale redelivery documentation and unused lease timestamps. These were addressed; the renewal DTO was reduced to its status enum.

### Final integrated review

Three fresh independent reviewers inspected the tracked and untracked implementation against HEAD: GPT-6.1 Sol correctness, GPT-6.1 Sol quality/simplicity, and GPT-6.2 Astra at high reasoning for architecture. Correctness and quality found no actionable issues. Architecture identified separate report translation paths, platform-sensitive lock-tag recognition, plugin/dependency teardown order, receipt values in logs, and stale runner-identity documentation. Corrections share the existing Orchestration report translation, handle LF/CRLF lock tags, explicitly dispose the plugin before scoped dependencies, log logical task IDs instead of bearer receipts, and update the contract text.

The architecture reviewer rechecked all affected paths after those corrections and found no remaining issues. Added checks exercise actual injected-dependency cleanup order, duplicate-safe scheduling of the next workflow task, and lock tags under both line endings. No runtime changes followed that focused re-review; only this record/retrospective was finalized. All five submitted feedback comments were addressed and resolved.

Validation commands (all with `-m:1 --no-restore -v:minimal`; final Core/Orchestration runs also used `--no-build` against the just-built assemblies):

| Command / filter | Result |
| --- | --- |
| `dotnet test StepWise.Core/StepWise.Core.csproj` | 23 passed, including 5 executor cases and 4 lock-tag cases |
| `dotnet test StepWise.Server/StepWise.Server.csproj --filter 'FullyQualifiedName~StepWise.Orchestration.Test'` | 23 passed; 1 pre-existing Docker experiment skipped |
| `dotnet test StepWise.Server.Tests/StepWise.Server.Tests.csproj --filter 'FullyQualifiedName~JobsTests\|FullyQualifiedName~TaskAttemptLifecycleTests\|FullyQualifiedName~RunnerExecutionTests\|FullyQualifiedName~ExecutionStopAuthorizationTests'` | 21 passed against PostgreSQL |

The integration checks exercise claim races, duplicate acknowledgement, stop fencing, expiry/no replay, deterministic workflow transformation failures, long-running lease renewal, uncooperative cancellation/capacity retention, lost acknowledgement with terminal renewal and a still-valid reporting window, and the real HTTP plugin through a workflow. The same host report is retried without re-executing the plugin. Existing stop authorization tests remain green. Test builds succeeded with existing repository warnings; no full-solution or external compute validation was performed.

The earlier legacy-upgrade test and SQL were removed following user clarification that the application is not deployed. InProc cannot forcibly terminate an uncooperative plugin and shares Server's failure domain. Host shutdown relies on the normal hosted-service shutdown budget and subsequent lease-expiry recovery; no remote-host or hard-process-kill guarantee is claimed.

### Readability feedback follow-up

The user identified dense code in [TaskAttemptService](../../../StepWise.Server/src/Orchestration/TaskAttemptService.cs) that implementation and review had missed. The follow-up separates bounded receipt polling from one receipt's activation transaction, uses descriptive local names, and gives queries, guards, state changes, and commits visible phases. Renewal is explicit rather than embedded in an eligibility condition. No lifecycle or ownership changes were intended.

A GPT-6.1 Sol worker implemented the cleanup; the coordinator reviewed the exact before/after diff and refined renewal/reconciliation guards. Three fresh, focused reviewers—GPT-6.1 Sol correctness, GPT-6.1 Sol quality/simplicity, and GPT-6.2 Astra/high architecture—reviewed only this cleanup and found no actionable issues. This was not another whole-foundation audit. The existing PostgreSQL integration filter above passed all 21 tests after the changes; whitespace checks passed. Both readability feedback comments were addressed.

### Direct driver launch follow-up — 2026-12-08

At the user's request, removed compute reservations and the InProc semaphore rather than replacing them with tickets. The driver accepts assignments directly and returns a completion/stoppage handle. Runner's fixed worker set is the sole per-process concurrency bound; a worker waits through reporting and cleanup before claiming again. Jobs receipts and orchestration leases are unchanged. Feature documentation now states launch acceptance, stop-request, completion, disposal, and concurrency responsibilities explicitly.

A GPT-6.1 Sol worker implemented the runtime/test changes. The cleanup test now exercises the actual worker loop: a second job remains unclaimed while cleanup is blocked, then succeeds after cleanup throws, without changing the first job's committed result. The existing focused PostgreSQL integration filter passed 21 tests with no failures or skips; existing build warnings remain. No new test count or full-solution/external-driver validation is claimed.

Fresh independent GPT-6.1 Sol correctness and quality/simplicity reviewers and GPT-6.2 Astra/high architecture reviewer inspected the reservation-removal diff, relevant docs, and affected lifecycle; all reported no actionable findings. This was a bounded review, not a repeat audit of the whole foundation. No runtime changes followed review. Earlier review records and linked diagrams describe prior planning states where capacity reservations existed; the current compute-driver and lifecycle sections above supersede those details.

### Executor naming follow-up — 2026-12-08

Renamed the shared executor service and its source/test files to `TaskExecutor`, describing its responsibility rather than orchestration's invocation tracking. Host references and documentation links follow the name; attempt identity, prepared input, reporting contracts, behavior, and project structure are unchanged. Five focused executor tests passed; Server build succeeded with 18 existing warnings and no errors. Fresh bounded correctness and simplicity reviews (GPT-6.1 Sol) and architecture review (GPT-6.2 Astra/high) found no actionable issues.

### Execution services and ticket fetch — 2026-12-08

The user approved moving the portable fetch/execute/submit lifecycle into TaskExecutor, with constructor-injected `ITaskExecutionServices` supplied by the host. Two GPT-6.1 Sol workers implemented Core and Server/test changes with separate file ownership. The host uses DI activation with an immutable bound adapter; plugin cleanup is method-owned and precedes scope disposal. The driver receives only a one-use opaque ticket. Assignment fetch validates current orchestration authority; execution-facing attempt identity is mapped to the ticket, keeping the Jobs receipt private. No persisted ticket model, capacity reservation, remote host, started event, log stream, or heartbeat policy was added.

Contract-stage Astra/high review prompted the receipt-to-ticket mapping, one-use local handoff, and post-fetch cancellation check. A separate fixed delivery timeout was not adopted: retries intentionally retain the previously accepted renewable-authority policy. Fresh independent final correctness/quality reviews (GPT-6.1 Sol) found no runtime issues. Fresh Astra/high architecture review identified stale current documentation and the now-Server-only `ReportDisposition` enum remaining in Core. Both were corrected; a focused recheck confirmed resolution. The enum now lives beside orchestration's attempt service without another abstraction or file.

Final validation: 28 Core tests passed; 23 focused PostgreSQL integration tests passed using the previously recorded integration filter. New coverage includes live ticket replay rejection, invalid tickets, stale receipt authority, fetched identity/input without receipt exposure, cancellation around fetch, delivery failure without a fabricated second report, and report-before-cleanup ordering. Existing lease, no-replay, stop, HTTP workflow, acknowledgement-loss, and dependency-cleanup tests remain green. Builds retain existing warnings; no full-solution or external-compute validation was performed. Whitespace and documentation links were checked. No runtime changes followed the final focused architecture recheck.

### Planning reviews

Initial scope research and two independent GPT-6.1 Sol reviews completed in conversation. Accepted refinements: reuse existing reservation authority, include plugin cancellation explicitly, use fresh persistence scopes, distinguish lease expiry from redispatch, and separate result delivery from execution retry.

Two fresh independent GPT-6.1 Sol reviewers reviewed this concrete proposal against source. Correctness review identified the deterministic output-rendering/advancement failure case; the plan now preserves execution evidence and terminalizes without replay. Simplicity review identified ambiguous ownership on uncertain launch; the InProc contract now defines a local acceptance handoff and defers remote uncertainty. Adopted its suggested bounded-worker simplification instead of a separate pending-result buffer.

Coordinator verified the rendering issue against TaskStep.Tick and accepted these refinements. Source research also identified atomic initial scheduling and consistent lock ordering as necessary integration work. The suggested alternative of retaining terminal Job rows was not adopted: TaskStep already retains the identity and result, and adding current-attempt status there avoids another permanent outcome store.

The user subsequently accepted the shared host-to-Runner reporting boundary. This supersedes the earlier executor-result-through-driver design and early compute-slot release during delivery retries. Two fresh independent GPT-6.1 Sol reviews found no architectural blocker. Accepted refinements: one local handle-completion join, since host lifetime encloses delivery; and separate pre-dispatch preparation failures from identity failures inside an accepted host. Future plugin-originated liveness is documented separately from Runner lease renewal, with enforcement deferred.

## Diagrams

- [Current InProc ticket fetch, execution, reporting, and cleanup sequence](https://lucid.app/lucidchart/f7675e3c-71f3-4d2d-98b5-1bc59adfb5da/edit) — source-grounded snapshot after the execution-services revision; 11 lifelines, with result handler/binding grouped and auth/DI details summarized. Normal execution plus concurrent renewal; failure/reconciliation branches and remote features omitted. Canvas validation and PNG inspection completed.
- [Work handoff and result submission](https://lucid.app/lucidchart/5817067a-7518-41c4-b2cc-02bcf98cd74d/edit)
- [Cancellation and execution loss](https://lucid.app/lucidchart/b0e6b4f6-ddd6-4bac-b6fc-f67fc2582bda/edit)

Documentation validation: relative-link existence and whitespace checks. See runtime validation above; the external execution diagrams describe the intended extension boundary, not an implemented TaskHost.
