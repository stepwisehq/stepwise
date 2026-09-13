# Orchestration design reconciliation

Checked: 2026-09-13

The implementation supports the paused-by-default, signal-driven execution model. The larger debugging vision is partly represented by stored state and breakpoint declarations, but retry, rewind, and historical forks are not complete operations. The README now makes those boundaries explicit.

## Evidence

| Design claim | Code evidence | Assessment |
| --- | --- | --- |
| One signal cranks the engine to its next wait | `Run.Execute` loops over `Tick`; `Hold` returns false. Input and task steps hold until their conditions are met. | Matches. One invocation can execute several steps. Waiting runs retain `Running` status. |
| Resume from durable state | `OrchestrationService._LoadForUpdate` locks and loads the run, data, revision, and steps. `Run.Init` reconstructs the cursor and step lookup. `Respond`, `Review`, and `TaskSucceed` apply changes and execute. | Matches the service-level resumption design. No generic signal log is present. |
| Persist state and task coordination | Resume methods wrap state changes and job operations in a transaction. `CreateExecution` schedules jobs before adding/saving the new run; `RunbookService.Execute` supplies an outer transaction. | Resume paths follow the intended boundary. Direct creation lacks the same atomic boundary, so a job can become visible before its run is saved. Already documented under transactions. |
| Previous outputs and signal inputs inform the next state | `Run._Continue` appends inter-step `RunData`; `Tick` selects data for the current step. Signal handlers mutate submission, review, and task-result fields. | Matches conceptually, with incomplete input capture. Human value dictionaries are ignored; signal fields are mutable rather than historical. |
| Inputs and outputs support debugging | `RunData` stores transferred JSON; `TaskStep.TaskOutput` holds the latest raw task result. `MonitorLoop` renders parameters in memory. | Partial. No separate rendered-parameter snapshot, complete signal/attempt history, or transition output for failed steps. Pass steps also lack an EF discriminator mapping. |
| Failed work can be retried without starting over | `TaskStep.HandleResult` sets `IsComplete` and retains an error on failure. Later success does not clear that error; `Tick` fails again. `TaskSucceed` removes the job after applying either success or failure. | Design goal, not a working recovery operation. Lease expiry redelivers unfinished jobs but does not reset failed steps. |
| Reentrancy across invocations | Production commands load the aggregate and call `Execute`. `_report` is initialized once per `Run` object and is not cleared by `Execute`. | Resumption is supported; repeated execution of the same object does not yield independent task reports. Terminal/current-step guards and command idempotency are also absent. |
| Debugging can stop or fork at a chosen boundary | Breakpoint declarations remain in shared contracts and `Run.cs`; EF configuration is commented out. No breakpoint check, rewind, retry, or fork operation was found in runtime/service/controller paths. | Future capability. Persisted current state alone does not reconstruct every historical boundary. |

## Source map

- [Interpreter and cursor](../../../server/src/Orchestration/Run/Run.cs)
- [Human signals](../../../server/src/Orchestration/Run/Steps/Input.cs)
- [Task completion](../../../server/src/Orchestration/Run/Steps/Task.cs)
- [Persistence and command boundary](../../../server/src/Services/Orchestration/OrchestrationService.cs)
- [EF mapping](../../../server/src/Orchestration/ModelConfiguration.cs)
- [Worker](../../../server/src/Runner/MonitorLoop.cs) and [job queue](../../../server/src/Jobs/JobService.cs)

## Validation and limits

`dotnet test server/StepWise.Server.csproj -m:1 --filter 'FullyQualifiedName~StepWise.Orchestration' --verbosity quiet -p:WarningLevel=0` passed: 23 passed, 1 skipped, 0 failed.

Existing interpreter tests cover immediate advancement, input/review holds and resumption, and task failure. They operate on in-memory aggregates; this run does not validate PostgreSQL reloads, transaction atomicity, or real task delivery. Recovery and history gaps above were established by source inspection. No runtime code was changed.
