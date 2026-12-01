# Workflow engine architectural review

Status: current-state assessment  
Reviewed: 2026-09-10  
Primary scope: `StepWise.Server/src/Orchestration`
Supporting scope: orchestration services and controllers, EF Core persistence, the backend runner and job queue, shared contracts, and runbook integration  
Out of scope: frontend architecture and behavior

System documentation: [Workflow engine](../StepWise.Server/src/Orchestration/README.md)

## Executive assessment

The workflow engine has a good prototype kernel: a small, readable state machine executes an immutable workflow revision, persists a materialized run, stops at explicit wait points, and delegates external work through a durable database queue. The definition/runtime split, revision pinning, and command-based step transitions are all sound foundations for a human-in-the-loop runbook product.

The implementation is not yet a dependable multi-tenant workflow engine. Several paths exposed by the API and model are incomplete, and the durability boundary does not yet provide the guarantees implied by a persisted engine. Most importantly:

1. Resource lookup is not consistently scoped to the authorized organization.
2. Workflow validation is both too shallow and ignored by callers, so malformed workflows can crash or spin forever.
3. Human input is represented throughout the model and API but submitted values are not applied; declared input specs cannot be materialized.
4. `PassStep` works in memory but is absent from EF Core's step discriminator mapping.
5. Task execution has a useful lease-shaped beginning, but no heartbeat, attempt policy, idempotency boundary, or robust completion contract.

The right direction is evolutionary rather than a rewrite: keep the definition, run aggregate, tick-to-hold loop, and database-backed jobs. First make their contracts explicit and complete, then add reliability features at the service/job boundary.

This review evaluates the backend documented in [Workflow engine](../StepWise.Server/src/Orchestration/README.md). It is intentionally separate from the descriptive system documentation so that current behavior is not confused with architectural judgment or a proposed target state. Accepted changes should be captured in focused ADRs or implementation specs.

## What is good

### 1. The definition/runtime/revision split is fundamentally right

`WorkflowSpec` describes intent, `BuilderExtensions` materializes execution state, and `Run` owns progress. Pinning a run to a revision prevents edits from changing an in-flight execution. This is the best architectural choice in the feature and should be preserved.

### 2. The state-machine loop is small and legible

The step/command protocol makes the happy path easy to reason about. Pass steps progress immediately, input and task steps hold, and external events resume the same aggregate. There is little indirection, and adding a genuinely supported linear step type is straightforward.

### 3. External effects are separated from state transitions

`RunReport` communicates scheduled and completed tasks without making `Run` depend on EF Core, the job table, or plugin activation. This keeps the core unit-testable and creates a natural transaction boundary in `OrchestrationService`.

### 4. PostgreSQL locking primitives are used in the right places

Run mutation uses `FOR UPDATE`; job checkout uses `FOR UPDATE SKIP LOCKED`. These are appropriate primitives for serializing commands against one run and allowing multiple workers to claim independent work without a central coordinator.

### 5. Data transformation is a first-class concern

Input selection, parameter rendering, result shaping, return placement, and output selection are separated into renderer components. Those components have the strongest focused test coverage in the feature. The model is expressive enough for task composition without making every task understand the whole run.

### 6. Runtime state is useful to product features

The persisted model already carries author, organization, current step, per-step status/timing/error data, reviewer/submitter identity, attachments, and inter-step JSON. That supports runbook history, activity lists, and operational reporting without reconstructing current state from logs.

## Architectural risks and implementation gaps

Severity reflects what should block relying on the engine for real multi-tenant automation, not how difficult a fix is.

### Critical: authorization and aggregate lookup are not bound together

Controllers authorize access to an organization and then load workflows or runs by globally supplied IDs without including that organization in the query. The service repeats the same pattern: execution creation selects a workflow by `WorkflowId` alone, while run mutation locks and loads by `executionId` alone. Examples include [workflow reads](../StepWise.Server/src/Orchestration/Controller.cs#L51), [run reads](../StepWise.Server/src/Orchestration/Controller.cs#L160), [execution creation](../StepWise.Server/src/Orchestration/OrchestrationService.cs#L25), and [run reload](../StepWise.Server/src/Orchestration/OrchestrationService.cs#L228).

The apparent invariant is “the authorized org owns the loaded aggregate,” but it is not enforced at the data boundary. A user with access to one organization and knowledge of another resource ID may be able to read or mutate the other organization's workflow/run. Every organization-owned lookup and command should include `OrgId`, or authorize the loaded resource itself. This is the first issue to fix.

### Critical: executable graph invariants are neither validated nor enforced

The validator only checks that `StartAt` is non-empty and the per-step validator is empty ([validator](../StepWise.Server/src/Orchestration/Validators.cs#L6)). Worse, create/update paths compute a validation result and discard it ([controller](../StepWise.Server/src/Orchestration/Controller.cs#L93), [service](../StepWise.Server/src/Orchestration/OrchestrationService.cs#L92)).

The runtime assumes that the start and every `Next` key exist, dereferencing a missing next step ([transition](../StepWise.Server/src/Orchestration/Run/Run.cs#L210)). `Execute` has no transition budget or cycle detection ([loop](../StepWise.Server/src/Orchestration/Run/Run.cs#L112)), so a cycle made only of pass steps can occupy a request indefinitely and continually append `RunData`. The runbook creation path intentionally starts with a null `StartAt`, which is reasonable for a draft but means draft validity and executable validity must be separate concepts.

Before a revision is executable, validation needs to establish at least:

- `StartAt` references a step;
- every nonterminal step has a valid `Next` reference;
- terminal steps do not rely on `Next`;
- all reachable step/spec/input/task types are supported;
- the graph obeys the chosen topology (currently a single acyclic path);
- step IDs and keys meet uniqueness/stability rules;
- reviewer principals and task names resolve;
- JSONPath and template expressions compile.

Validation failure must prevent publication/execution and produce a structured client error. A transition budget should still protect the runtime from corrupted stored definitions.

### Critical: the advertised human-input path does not collect input

The definition supports Boolean and Text inputs, EF maps four runtime input subclasses, and the API accepts a dictionary of response values. Yet the builder's input switch throws for every input spec ([builder](../StepWise.Server/src/Orchestration/Run/Builder.cs#L36)); `InputStep.Respond` only records submitter and time while ignoring the values ([response](../StepWise.Server/src/Orchestration/Run/Steps/Input.cs#L62)); and the lower-level setter has its value mutation commented out ([step response](../StepWise.Server/src/Orchestration/Run/Step.cs#L75)).

Only empty input steps and user-based review can currently work. Group reviewers are copied but never accepted by `Review`, and `OrchestrationService` never populates `GroupMap`. The intended “forms plus approval” design is therefore substantially ahead of its implementation.

Choose and complete a small initial contract—probably Text, Boolean, and approval—across definition, builder, persistence, DTO, and validation. Remove or explicitly mark the rest as future vocabulary until each is end-to-end functional.

### Critical: in-memory and persisted step-type support disagree

The JSON converter, builder, runtime dispatch, and unit tests all support `PassStep`. EF Core's TPH discriminator maps only `InputStep` and `TaskStep` ([entity configuration](../StepWise.Server/src/Orchestration/ModelConfiguration.cs#L34)); the generated migration likewise has no pass subtype. A workflow that uses the engine's simplest step can execute in memory and then fail when its run graph is added to EF.

There should be one explicit supported-step catalog consumed by serialization, validation, materialization, persistence, and API metadata, or at minimum one integration test that persists and reloads every supported step type. This does not require a large plugin abstraction for control-flow steps; it requires one source of truth and an end-to-end compatibility test.

### High: task delivery is leased but not yet reliable

The job table and `SKIP LOCKED` checkout suggest an at-least-once delivery design. Checkout assigns a reservation and fixed 30-second visibility window ([job checkout](../StepWise.Server/src/Jobs/JobService.cs#L26)). The worker provides no heartbeat, attempt count, timeout, backoff, dead-letter state, or cancellation token to the task ([monitor](../StepWise.Server/src/Runner/MonitorLoop.cs#L36)). A task running longer than 30 seconds can be leased and executed again. The later checkout overwrites the step token, so the first worker's valid completion may then be rejected. External side effects may already have occurred twice.

The contract needs an explicit delivery guarantee. A pragmatic design is at-least-once delivery with:

- a persisted attempt/lease record and configurable lease duration;
- heartbeat/lease extension for active work;
- compare-and-complete using job ID plus reservation token;
- an idempotency key passed to plugins;
- bounded attempts with retry/backoff and terminal failure;
- stale-job reconciliation and metrics.

The run transition and job insertion/deletion should commit atomically. Most resume paths already use a shared transaction, but direct `CreateExecution` schedules before attaching and saving the new run ([creation order](../StepWise.Server/src/Orchestration/OrchestrationService.cs#L49)), leaving an avoidable orphan/race window.

### High: the secret/template execution context is not wired in production

`Run` parses referenced secret names and asks `RunEnvironment.SecretResolver` for them, but every service resume path constructs the default environment, whose resolver always returns an empty dictionary ([environment](../StepWise.Server/src/Orchestration/Run/RunExecutor.cs#L3)). `SecretService` does not implement that contract. The worker also constructs its task render context with an empty secret set. Secret rendering is demonstrated only by a unit test that injects `SimpleSecretResolver` manually.

Inject a scoped, organization-aware resolver into the orchestration boundary, define workspace precedence, and ensure secret values are never placed in logs, DTOs, or persisted run data accidentally. Treat missing secret references as validation or execution errors rather than silently rendering empty values.

### High: the public model promises more control flow than the interpreter implements

Shared backend enums include success, fail, group, timed-out, and aborted states; `WorkflowSpec` defines fail and nested group steps; gRPC task completion methods exist. Serialization and `BuilderExtensions` support only Input, Task, and Pass, the run owns only one current step, and the gRPC completion methods are stubs. There are no choices, parallel branches, joins, retries, compensation, timers, or signals.

This is not inherently a flaw—a linear workflow with human and task waits is a valuable product. The flaw is the ambiguous contract. Name and document the current topology as a linear, single-cursor workflow, then either remove unsupported vocabulary or introduce it only with end-to-end behavior. Parallel/group execution would require a different runtime cursor model and should be an explicit future design, not an incremental enum addition.

### High: lifecycle commands are not guarded or idempotent

`Run.Execute` does not reject terminal runs, and response/review/task-result methods do not require that their target is the current running step. Replayed commands can mutate completed steps or append duplicate terminal data. `RunReport` is stored on the aggregate and accumulates rather than representing one invocation's new effects. These behaviors make retries—the normal case in a durable system—unsafe.

Define a small command contract around `(run ID, expected current step ID, command/idempotency ID)`. Check run and step state before mutation, make duplicate completion return the prior outcome, and create a fresh effect report for each execution invocation.

### Medium: persistence rehydration is more fragile than it needs to be

EF materializes the aggregate and callers must remember to call `Run.Init`, which rebuilds `StepsByKey`, restores `CurrentStep`, and overwrites each persisted step spec from the workflow revision ([rehydration](../StepWise.Server/src/Orchestration/Run/Run.cs#L104)). At the same time, step rows persist `Spec`, `Type`, `NextStepKey`, and `IsTerminal`, duplicating definition data.

Pick a single authority. The simplest current fit is for the immutable workflow revision to own step configuration and runtime rows to own only execution state plus the stable step key/ID. Encapsulate the one required rehydration query in the orchestration service and test a full save/clear-tracker/reload/resume cycle. Keeping behavior on EF entities is fine; duplicating configuration and relying on manual repair is the risk.

### Medium: observability and audit history are insufficient for operations

The current snapshot records useful status and timing, but task lease/attempt history, command IDs, transition reasons, review history, failure classification, and structured logs are absent. The monitor catches all exceptions and logs only a stack-trace string. Operators cannot reliably answer why a run is stuck, whether work is retrying, or which command caused a transition.

An append-only enterprise event store is unnecessary. A compact `run_events` or task-attempt table plus structured logs and metrics for run transitions, queue age, lease expiry, retry count, and terminal failures would provide the needed supportability.

### Medium: test coverage verifies the interpreter, not durability

The existing tests cover linear in-memory transitions and renderer behavior, which protects the kernel. They do not persist and reload a run, exercise controller/service authorization, validate invalid graphs, run two competing workers, cross a lease timeout, replay a completion, or verify transaction rollback. Several run tests use `async void`, weakening their value as regression tests.

The most valuable next tests are boundary tests rather than more isolated step assertions:

1. persist and reload Input, Task, and Pass runs;
2. resume after simulating process loss at each save/schedule boundary;
3. reject cross-organization IDs on every command/query;
4. reject missing links and non-holding cycles before execution;
5. verify one logical task completion under duplicate delivery;
6. submit typed input values and confirm the next step receives them.

## Intended design versus implementation

| Apparent intent | Current reality | Gap |
| --- | --- | --- |
| Versioned, reproducible runs | Runs pin a workflow revision | Largely achieved |
| Durable pause/resume | Run and step state persist and commands lock the run | Good basis; lifecycle/idempotency gaps remain |
| Linear composition of pass, task, and human steps | In-memory happy paths work | Pass persistence and human values are incomplete |
| Multi-tenant isolation | Entities carry `OrgId` and controllers authorize org operations | Loaded IDs are often not scoped to that org |
| Valid authored workflows | FluentValidation is registered | Rules are minimal and results are ignored |
| Database-backed distributed workers | Jobs use visibility and `SKIP LOCKED` | Lease completion, heartbeat, retry, and recovery contracts are missing |
| Secret-aware task parameters | Parser and resolver seam exist | Production paths use the empty resolver |
| Extensible state vocabulary | Enums/specs mention groups, fail, timeouts, and aborts | Runtime, persistence, and API support only a subset |
| Auditable human workflow | Current reviewer/submitter and timings persist | Values and decision history are incomplete |

## Recommended sequence

### Phase 1: establish a trustworthy linear engine

1. Scope every load/mutation by organization or authorize the loaded resource.
2. Define draft versus executable workflow validity; enforce full linear-graph validation before execution.
3. Align supported types across JSON, builder, EF, and API contracts; add persistence round-trip tests.
4. Complete the smallest useful input/review slice end to end.
5. Wire an organization/workspace-aware secret resolver.
6. Guard commands by current run/step state and make completions idempotent.

### Phase 2: make task execution operationally durable

1. Make run transition and job changes one transaction in every path.
2. Introduce lease renewal, attempt records, backoff, terminal failure, and stale-work reconciliation.
3. Pass cancellation and idempotency context to task plugins.
4. Replace the manually started polling loop with a lifecycle-owned `BackgroundService` and structured telemetry.

### Phase 3: decide the product's control-flow boundary

Choose explicitly between:

- a focused linear runbook engine, removing unsupported group/branch vocabulary; or
- a graph engine, redesigning the single `CurrentStep` cursor into active execution tokens with defined join, cancellation, and data-merge semantics.

Do not add parallel/group behavior until the phase 1 and 2 invariants are solid; concurrency magnifies every current ambiguity.

## Architectural decision summary

Keep:

- immutable workflow revisions;
- materialized durable runs and steps;
- the command-based tick-to-hold interpreter;
- JSON transformation as part of step composition;
- PostgreSQL-backed jobs and row-level locking;
- a cohesive domain model without repository/interface ceremony.

Change first:

- make tenant ownership part of every aggregate query;
- treat executable validation as a real gate;
- make the advertised three step types and initial input types work through persistence;
- define idempotent run commands and at-least-once task semantics;
- wire secrets and operational telemetry at the service boundary.

The architecture is promising, but today it should be understood as a partially implemented linear workflow prototype. With the first two phases above, it can become a strong production foundation without discarding its clearest ideas.
