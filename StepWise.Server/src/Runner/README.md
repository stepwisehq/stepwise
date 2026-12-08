# Runner

Runner is hosted inside Server. The default InProc driver executes plugins from Core in a per-attempt DI scope; no separate executable is required.

## Ownership and flow

1. [RunnerService](RunnerService.cs) uses a fixed set of workers to ask [TaskAttemptService](../Orchestration/TaskAttemptService.cs) to claim work. Orchestration retains the checkout receipt as its durable attempt token. Runner starts renewal and binds the claim to a fresh, opaque assignment ticket.
2. [InProcComputeDriver](Compute/InProcComputeDriver.cs) receives only that ticket. It schedules [ExecutionHost](ExecutionHost.cs) inside a per-execution DI scope and returns a completion/stoppage handle. No prepared input, author identity, or Jobs receipt travels through the driver.
3. The host consumes the ticket once and uses `ActivatorUtilities` to construct an immutable `LocalTaskExecutionServices` adapter and [TaskExecutor](../../../StepWise.Core/Execution/TaskExecutor.cs) from DI dependencies. Unknown or already-consumed tickets do not start an executor.
4. TaskExecutor calls `ITaskExecutionServices.GetAssignmentAsync`. The local adapter calls orchestration's preparation service through a fresh persistence scope, validating current receipt authority and rendering owned input. It establishes the workflow author's identity before plugin activation. The execution-facing `AttemptId` is the ticket, not the private Jobs receipt.
5. TaskExecutor activates and runs the plugin, then calls `SubmitResultAsync`. The local adapter delivers through Runner's result handler; orchestration commits the result, workflow advancement, and Jobs operations atomically. The compute handle never carries task results.
6. Transient report failures retry the same result, not the plugin. Delivery follows the remaining renewable ownership window, not a separate fixed timeout. A terminal renewal preserves that last window for acknowledgement retry; an acknowledged result ends renewal. Permanent reporting failure ends delivery and renewal, allowing expiry reconciliation even if cleanup blocks.
7. TaskExecutor disposes its plugin after reporting finishes and before the driver disposes its DI scope and injected dependencies. A worker does not claim another task until the handle completes through all cleanup. Cleanup failures cannot replace a committed result. Cancellation is requested through the driver-owned asynchronous stop operation.

Orchestration owns durable eligibility, stop decisions, lease validation, and terminal outcomes. PostgreSQL time determines authority; Runner uses a conservative local countdown measured from the start of each database request, rather than comparing server clocks.

## Execution services

`ITaskExecutionServices` is bound to one execution. `GetAssignmentAsync` fetches the prepared assignment; `SubmitResultAsync` delivers its final outcome. TaskExecutor has no ticket lookup, transport, authentication, database, lease-renewal, or retry-policy knowledge. Plugin activation and execution failures become task failures; assignment/authentication failures become preparation failures. Submission failures are not reclassified as plugin failures.

The executor owns its plugin within the execution method rather than relying on container disposal order. Its constructor dependencies are supplied through DI, including the bound services adapter. Execution cancellation is checked before and after assignment fetch. Once a plugin produces a result, submission uses the adapter's reporting authority, independently of the execution cancellation token.

Tickets are ephemeral, single-use InProc bootstrap capabilities, not capacity reservations or persisted attempts. The pending ticket is removed when the host binds it; the bound adapter keeps the claim for subsequent fetch/report calls. Runner removes an unused ticket when dispatch ends. This is not a remote credential protocol. A future external host will supply an authenticated remote adapter; started signals, logs, progress, and plugin heartbeats are deferred.

## Compute contract

- `IComputeDriver.Start` accepts one assignment and returns its execution handle. Throwing before returning means no execution was accepted; failures after acceptance surface through the handle's `Completion` task.
- `ComputeExecution.RequestStopAsync` requests environment-specific stoppage; completing the request does not mean execution has stopped.
- `ComputeExecution.Completion` ends only after execution, host reporting, and scope cleanup finish. It carries no task result; only an orchestration-committed report establishes the task outcome.
- Runner awaits completion before disposing the handle. Disposal releases handle resources; it is not a stop request or a substitute for awaiting cleanup.
- Runner owns concurrency through its fixed worker set. The driver owns each execution's scope, scheduling, and cancellation resources, without a separate admission counter or reservation ticket.

## Configuration

Settings bind from the `Runner` configuration section:

| Setting | Default | Meaning |
| --- | --- | --- |
| `MaxConcurrency` | `1` | Number of Runner workers **per server process**, not deployment-wide |
| `LeaseDuration` | `00:00:30` | Ownership window |
| `RenewalInterval` | `00:00:10` | Renewal cadence; must be shorter than the lease |
| `PollInterval` | `00:00:01` | Idle dispatch and independent reconciliation cadence |
| `RetryInterval` | `00:00:01` | Result delivery retry delay |

Concurrency and intervals must be positive. Runner workers are the concurrency bound; drivers do not independently limit admission. Each server process has its own worker set; receipt ownership does not require a consumer ID. Database claims prevent replicas from claiming the same attempt. Automatic polling is disabled in the `Test` environment; integration tests drive the same runner explicitly.

## Failure and shutdown semantics

- Duplicate committed reports are acknowledged even after their queue row is removed. Stops and expired leases fence new result acceptance; late reports cannot reopen the workflow.
- Preparation and known-not-started launch failures produce named failures. Plugin errors become task outcomes. Compute failure alone is never evidence of task success.
- Reconciliation is independent of free capacity. Expired active attempts become `StepWise.ExecutionLost` and fail the workflow, **without automatic execution replay**. Never-claimed work remains claimable.
- A deterministic workflow transformation failure preserves the task's result and records a distinct workflow engine error. A transient database failure retries delivery.
- Stopping a workflow invalidates ownership transactionally. The active runner observes rejection on its next renewal and requests cancellation through the driver.
- Shutdown stops claims and renewal and requests cancellation. Reporting can use its remaining authority window while the host drains within its shutdown budget. Work unresolved when the process exits is recovered through expiry.
- InProc cannot force-kill arbitrary plugin code. A plugin ignoring cancellation retains its scope and capacity until it exits or the server process ends. Ownership renewal is **not** plugin responsiveness monitoring, and side effects are not exactly-once.

## Deferred boundaries

Compute-capacity reservations are intentionally omitted. Runner controls concurrency; the driver owns launch and execution lifetime. Revisit driver-specific admission only when a concrete backend needs it. Jobs receipts remain the separate authority for task execution.

A future external TaskHost should supply the same execution-bound services interface through a shared remote adapter, not a result API per compute driver. Attempt-scoped credentials, transport, external driver provisioning/reconciliation, and remote termination are not implemented.

Future plugin-originated heartbeats belong in execution context and the host reporting path. Runner will enforce the chosen task liveness policy and request stoppage through the driver. No heartbeat/watchdog placeholders or force-kill behavior are implemented in this foundation.

See the [work record](../../../specs/work/2026-12-06-runner-foundation/README.md) for scope, validation, and design diagrams.
