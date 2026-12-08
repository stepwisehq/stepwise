# Workflow engine

Status: high-level design and current implementation\
Documented: 2026-09-13\
Primary scope: `StepWise.Server/src/Orchestration`\
Supporting scope: backend orchestration services and controllers, EF Core persistence, the runner and job queue, shared contracts, and runbook integration\
Out of scope: frontend architecture and behavior

## Purpose

The workflow engine coordinates JSON transformations, human input and review, and backend tasks as durable workflow runs. Workflows can be managed and started through the orchestration API. Each runbook also owns a workflow, executed with a snapshot of its published document. The feature folder owns its server-specific API DTOs and entity mappings, while shared transport contracts remain in the core project.

This document starts with the design intent, then explains the architecture and current execution model. Debugging and recovery goals are distinguished from implemented capabilities in [Debugging, retry, and forks](#debugging-retry-and-forks). Implementation details and current limitations follow.

## Guiding principles

### Paused by default

A workflow waits as durable state until an external signal gives it work to do. Each signal “cranks” the engine: advance as far as possible, persist the result, and await the next signal. Waiting is the normal mode of operation.

### Resume from explicit state

A workflow should be reentrant: each invocation can reconstruct its context from stored state and continue where it left off. Previous step outputs and incoming signal inputs supply the data for the next state, interpreted against the run's selected workflow definition.

### Make iteration and debugging practical

Debugging a later step should not require starting the workflow over and repeating successful work. Preserve inputs and outputs so engineers can inspect what happened, retry a failed step, and explore an alternative execution from saved context. These goals guide the engine's design and its debugging features.

## Vocabulary

| Concept | Meaning | Representation |
| --- | --- | --- |
| Workflow | Stable identity for an authored automation | `Workflow` |
| Workflow revision | Numbered JSON definition used by a run | `WorkflowRevision` + `WorkflowSpec` |
| Step specification | Declarative step configuration and next transition | `AbstractStepSpec` subclasses |
| Run | Durable execution aggregate and current cursor | `Run` |
| Runtime step | Materialized status and type-specific execution state | `Step` subclasses |
| Run data | JSON transferred from one step to the next | `RunData` |
| Job | Persistent task availability and reservation record | `Job` |
| Task plugin | Named implementation of an external action | `TaskRegistry` + `ITask` |
| Run report | Task scheduling and completion intents accumulated while a loaded run executes | `RunReport` |

The code still uses “execution” in API and service names. In the orchestration domain, that concept is represented by `Run`.

## Architecture

The engine is a linear, single-cursor interpreter. A workflow chooses one starting step, and each nonterminal step names one next step. The architecture separates three responsibilities:

- **Workflow definition:** versioned JSON describes the steps and their transitions. Each run pins one revision so later edits do not change an in-flight execution.
- **Execution state:** the `Run` and `Step` domain entities own transitions and waiting rules. EF Core persists those same entities, keeping state and behavior together.
- **External work:** the engine emits task scheduling intent. The orchestration service and job queue persist that intent, and a worker executes the task plugin and returns its result as a new signal.

```mermaid
flowchart LR
    API[Runbook or orchestration API] --> Service[OrchestrationService]
    Service --> Revision[(Workflow revision)]
    Revision --> Builder[Run builder]
    Builder --> Run[Run aggregate]
    Run -->|tick until hold or terminal| Step[Current runtime step]
    Step -->|continue| Run
    Step -->|human wait| State[(PostgreSQL runtime state)]
    Step -->|task wait| Job[(Job row)]
    Job --> Worker[RunnerService]
    Worker --> Plugin[ITask plugin]
    Plugin -->|result| Service
    Service --> Run
    Run --> State
```

The major backend responsibilities are divided as follows:

- [`WorkflowSpec`](WorkflowSpec.cs) defines the serialized workflow language and data-rendering settings.
- [`BuilderExtensions`](Run/Builder.cs) materializes one runtime step per definition step and maps configured reviewer names through a supplied build context.
- [`Run`](Run/Run.cs) owns the execution cursor, transition loop, run status, and inter-step data creation.
- [`Step`](Run/Step.cs) and its subclasses own type-specific waiting and completion rules.
- [`OrchestrationService`](OrchestrationService.cs) is the persistence and command boundary. It loads and locks aggregates, invokes them, and translates run reports into job changes.
- [`OrchestrationModelConfiguration`](ModelConfiguration.cs) maps workflow revisions, runs, runtime steps, inputs, and run data to EF Core.
- [`JobService`](../Jobs/JobService.cs) persists task scheduling intents.
- [`TaskAttemptService`](TaskAttemptService.cs) owns durable claim, preparation, renewal, completion, and loss reconciliation.
- [`RunnerService`](../Runner/RunnerService.cs) coordinates capacity, execution, reporting, and renewal through fresh operation scopes.
- [`OrchestrationController`](Controller.cs) exposes workflow, run, response, review, attachment, and reporting endpoints.
- [`PageService`](../Pages/PageService.cs) starts a workflow run from the exact document and workflow revisions in a page publication.

## Workflow definitions and revisions

A `Workflow` supplies stable identity, organization, author, and display name. Its `WorkflowRevision` children use `(WorkflowId, Revision)` as their key. Update paths create a new numbered revision rather than modifying the latest row.

The revision stores `WorkflowSpec` as JSON. A specification contains:

- `StartAt`, the key of the first step;
- `Steps`, a dictionary from stable step key to polymorphic step specification.

The serialized discriminator is `type`. The JSON converter currently recognizes these definition types:

| Definition type | Role | Runtime implementation |
| --- | --- | --- |
| `Input` | Wait for submission and optionally review | `InputStep` |
| `Task` | Wait for a named task plugin | `TaskStep` |
| `Pass` | Transform data without an external wait | `PassStep` |

`FailStepSpec` and `GroupStepSpec` exist in the C# model but are not registered with the polymorphic JSON converter or run builder. They are not executable workflow types in the current engine.

`End = true` makes Input, Task, or Pass terminal. Otherwise its `Next` property names the next definition key.

### Draft and executable definitions

Runbook creation produces an empty workflow revision with `StartAt = null`, allowing a workflow to exist while it is being authored. The current backend does not implement a separate publication or executable-validation state. Callers can therefore encounter draft definitions through execution paths.

`WorkflowDefinitionValidator` is registered in dependency injection. It currently checks only that `StartAt` is non-empty. The workflow create and update paths invoke it but discard the result, so validation does not prevent an invalid revision from being saved or executed.

## Runtime model

Starting a revision calls the `BuilderExtensions.Create` extension. The builder creates all runtime steps up front, copies the organization to each step, assigns the initiating user to the run, and maps configured review users and groups from `BuildContext`. The production start path supplies a user map but no group map, so a definition containing group reviewers cannot currently be built. `Run.Init` builds the in-memory step-key index and resolves `CurrentStepId` after both initial construction and EF materialization.

A run has one `CurrentStep`. All definition steps are materialized even though only steps on the path from `StartAt` are visited. Each runtime step retains:

- its definition key and generated runtime ID;
- organization and run ownership;
- pending, running, succeeded, or failed status;
- start, finish, and duration values;
- error and error-cause fields;
- type-specific state such as approval, submission, task token, or task output.

The run itself is Running, Succeeded, or Failed in implemented paths. TimedOut and Aborted are declared in shared contracts but have no transition behavior.

## Execution lifecycle

### One signal, one invocation

The lifecycle is **signal → advance → persist → await another signal**, ending when the run reaches a terminal outcome. Starting a run supplies the initial signal. User submissions, review decisions, and task results trigger subsequent invocations; webhooks are a future signal source.

For an existing run, the service loads its durable state and pinned definition, applies the signal, invokes the interpreter, and saves the resulting state and job changes. One invocation can traverse multiple immediately satisfiable steps before reaching a wait or terminal outcome. The [transaction details](#transactions-and-concurrency) describe the current persistence boundaries.

Signals currently enter through specific service methods: `Respond`, `Review`, and `TaskAttemptService.CompleteAsync` (which accepts both successful and failed task results). They update the addressed step's fields before calling `Run.Execute`; there is no generic signal envelope or persisted signal log.

Paused describes execution, not a separate run status: a waiting run remains `Running`, with no interpreter invocation kept alive for it. Task workers operate independently while the workflow awaits a result.

### Starting a run

`OrchestrationService.CreateExecution` loads the latest workflow revision, resolves users referenced by input-step reviews, builds a `Run`, and invokes `Run.Execute`. This first invocation selects `StartAt` and continues until it reaches a hold or terminal result.

Runbook execution wraps this operation with the selected page publication and stores the resulting run through `RunbookExecution`.

### Tick-to-hold execution

`Run.Execute` repeatedly calls `Tick` while a step asks to continue. A tick:

1. selects `StartAt` if the run has no current step;
2. finds the current runtime step and its revision specification;
3. loads the `RunData` whose `InputStepId` targets that step;
4. scans the current step specification for referenced secrets and builds template context;
5. dispatches to the matching runtime/specification pair;
6. interprets the returned command.

The command vocabulary is:

| Command | Run behavior |
| --- | --- |
| `Continue` | Start the named next step, move the cursor, and append its input `RunData` |
| `Hold` | Stop the in-process loop while leaving the run Running |
| `Succeed` | Append terminal output and mark the run Succeeded |
| `Fail` | Mark the run Failed |
| `Error` | Mark the run Failed |

### Human commands and stop

Bulk response and review endpoints reload the run under `FOR UPDATE`, mutate the addressed step, resume execution, translate its report into job operations, and save in one transaction. Stop reloads the run under the same lock, marks running steps and the run failed, deletes task jobs, and saves. These command paths reject already-terminal runs, but do not enforce that the addressed human step is the current step.

## Step behavior

### Pass steps

A Pass step is always satisfiable. It selects input, optionally renders `Parameters`, optionally replaces that result with its fixed `Result`, applies the output shaping settings, and then either continues or succeeds. Consecutive Pass steps execute within the same call to `Run.Execute`.

### Input and review steps

An Input step evaluates separate submission and review conditions. With neither declared inputs nor review, it waits for a response, which currently records only the submitter and submission time. With an individual-user review and no declared inputs, the review alone satisfies the step; it records the decision, reviewer, and review time, and a rejection fails the run.

The definition and persistence models contain typed input concepts, but the builder throws for every declared input specification and the response method ignores the submitted value dictionary. Consequently, empty submission markers and individual-user reviews are the only working human interactions. Group review is represented in the model but is neither resolved by the production build path nor accepted by the review check. Although `InputStepSpec` declares the same transformation-shaped properties as Task and Pass, it does not implement the renderer interfaces, so those properties have no runtime effect.

### Task steps

A Task step holds until `HandleTaskResult` sets its output and completion flag. When the run first enters the step, `RunReport.ScheduledTasks` includes it. `OrchestrationService` converts that intent into a `Job` keyed by runtime step ID.

The in-process Runner uses a fixed set of workers; each claims one task and waits for execution and cleanup before claiming another. `TaskAttemptService` first receives a queue delivery through Jobs in a short transaction, then tries to lock the run without blocking other runs. Activation conditionally renews that receipt and retains the activating receipt as the immutable task token and records active attempt state in one transaction. Only never-claimed current tasks in running workflows may execute. Redelivery of a previously active attempt records loss rather than replaying execution. Preparation renders the pinned definition's input outside the locking transaction. Runner launches the local host with an opaque assignment ticket. Core's shared executor fetches preparation through its host-supplied services adapter, which establishes the run author's identity. The private receipt is mapped to the ticket as the execution-facing attempt ID; it is not exposed to the driver or plugin.

The shared executor submits the result through its host-supplied services adapter to Runner, independently of the compute driver. Result delivery retries do not rerun the plugin. Completion validates the full attempt identity and unexpired ownership, then records the outcome, advances or fails the workflow, and removes its job in one transaction. Matching committed results remain acknowledgeable after job deletion. A failed result bypasses success-output rendering; a deterministic workflow transition error preserves the executor outcome while failing the run with a distinct engine error.

Runner renews active leases while preparation, execution, or delivery continues. Expired attempts are reconciled into a named lost outcome and fail the run without automatic replay: external side effects may already have happened. Stop fences subsequent reports; cancellation is cooperative. Compute capacity remains occupied until execution and its DI scope actually finish, even after the durable outcome is committed or the task ignores cancellation. The default concurrency is one per process; this is not a deployment-wide limit.

There is no automatic execution retry, append-only attempt history, plugin heartbeat/watchdog, or force termination for InProc work. TaskStep retains only the current attempt's identity, status, output, and error evidence. Future explicit retry policy must not reset expired work implicitly.

For a nonterminal Task step, output rendering determines the data passed to the next step. For a terminal Task step, the current implementation stores the raw task output as terminal run data and bypasses the rendered output.

## Debugging, retry, and forks

Retained step inputs and outputs provide the context for inspecting failures and continuing from work already completed. The intended debugging operations build on that foundation:

| Operation | Intent |
| --- | --- |
| Inspect | See the inputs, outputs, and state that explain a step's outcome |
| Retry | Reattempt a failed step using its saved context without repeating successful predecessors |
| Fork | Start an alternative execution from a chosen step boundary, preserving the original run for comparison |

The goal is to make a workflow forkable at any point where the necessary execution context can be reconstructed. A fork here is a separate execution from saved context, not parallel branches within one run.

### Current support

Normal resumption and persisted inter-step data are implemented. Arbitrary rewind, retry of a failed step, and historical forking are not currently exposed as complete engine operations. Breakpoint types exist, but their persistence configuration is commented out.

In particular, a failed task result marks the task complete, records its error, fails the run, and removes its job. Supplying a later successful result does not clear the task's earlier error. Recovery needs an explicit reset and rescheduling operation; calling `Execute` again does not provide that operation. `RunReport` also accumulates task intents for the lifetime of a loaded `Run`, so repeated calls on the same object do not produce independent reports. The production resume path loads the aggregate and reconstructs its cursor for each command.

The stored model is a mutable run snapshot plus inter-step data; it does not preserve every historical signal or attempt. Reconstructing a past boundary requires sufficient history. Retrying an external task also needs to account for effects it may already have produced. The host can retry result delivery for the same attempt, as described under [Task steps](#task-steps), but expired execution is not automatically replayed. Explicit execution retry and failed-step recovery remain future work.

## Data transformation and templates

Task and Pass specifications implement the input/output renderer contracts:

- `InputPath` selects part of the previous step's JSON using JSONPath.
- `Parameters` replaces selected input with a recursively rendered JSON object.
- `Return` builds a result object using the task or Pass result as the JSONPath context.
- `ReturnPath` replaces the whole value at `$`, or inserts the result into the prior input after converting the path to a JSON Pointer.
- `OutputPath` selects the JSON passed to the next step.

String values beginning with `$` are interpreted as JSONPath expressions. Other strings are rendered as Fluid templates. Production context always includes run and step metadata. Parameter rendering additionally exposes the selected input, and secret values can be included through the run environment's resolver.

`TemplateContextSet` declares an `Output` member, but current render paths never populate it. `TemplateParser` also detects `vars.<name>` references, but the context has no variables member and production code does not resolve variables. Output and variable references should therefore be treated as incomplete model surface, not usable template context.

Production orchestration paths currently construct the default `RunEnvironment`, whose `SimpleSecretResolver` returns an empty dictionary unless explicitly initialized. The secret database service is not connected to `ISecretResolver`.

## Persistence model

The orchestration model uses PostgreSQL through the application's pooled `StepWiseDbContext`:

| Table | Contents |
| --- | --- |
| `workflows` | Stable workflow identity |
| `wf_revisions` | Numbered JSON workflow definitions |
| `wf_runs` | Run status, revision link, author, and current step ID |
| `wf_steps` | Materialized step state using TPH inheritance |
| `wf_inputs` | Materialized typed input state using TPH inheritance |
| `wf_data` | JSON passed between steps and terminal output |
| `jobs` | Pending task work and visibility reservation |

`Run.CurrentStep` and `StepsByKey` are not mapped. `CurrentStepId` persists the cursor, and `Run.Init` reconstructs both values after loading. Runtime step rows also persist a serialized `Spec`, but `Run.Init` replaces it with the corresponding specification from the pinned workflow revision.

EF's runtime-step discriminator currently maps Input and Task. Pass is not mapped despite being supported by the builder and interpreter.

`RunData` records the producing step ID and/or consuming step ID. On transition, the output from the old current step becomes the input associated with the new current step. Terminal output has an output step ID and no input step ID.

This preserves the JSON transferred between steps, not every intermediate value used to execute them. Rendered task parameters are computed by the worker without a separate persisted snapshot. `TaskStep.TaskOutput` retains the latest raw task result, while review and submission fields retain their latest values; submitted value dictionaries are currently ignored. A failed step does not append transition output to `RunData`. These boundaries matter when using saved data for debugging or reconstructing a prior execution context.

## Transactions and concurrency

Reentrancy means resumption across separate invocations. Commands against the same run are serialized; reentrancy does not itself guarantee idempotency when a signal is delivered twice or an external task is repeated.

Run-changing service methods open a transaction when the caller has not already supplied one. They acquire a PostgreSQL row lock on the run ID before loading the full aggregate. This serializes concurrent response, review, task-result, and stop commands for the same run.

After the initial short receive transaction, task lifecycle mutations lock the run before calling Jobs, recheck eligibility and receipt ownership, and use the database clock for leases. Jobs remains the only lease authority; task attempt state owns the no-replay policy. Queue keys are not globally unique, and the original receipt value also identifies the execution attempt. A later queue delivery never overwrites that durable token. The runtime task ID is already specific to one workflow execution, so the job key does not need another persisted queue ID. Renewal reads only the narrow run/task state needed for validation, not the workflow aggregate. Completion, stop, and expiry serialize against the same run state. Every lifecycle operation uses a fresh short-lived persistence scope, independent of the plugin execution scope.

Resume operations and direct execution creation save run state and queued jobs in the same transaction. Terminal runs cannot be resumed or stopped into a different outcome.

Reconciliation enumerates Orchestration’s active attempts and asks Jobs whether each original receipt is still current. Preparation uses the same service check; neither operation reads queue tables directly. Receipt-fenced acknowledgement remains part of the result transaction, not a separate preflight read.

The application has no live deployment to upgrade. The EF migration establishes the schema only; no legacy queue repair or mixed-version rollout machinery is included.

## Backend API surface

The orchestration controller exposes backend operations for:

- creating, updating, and retrieving workflow revisions;
- starting, retrieving, listing, and stopping executions;
- submitting bulk input responses;
- submitting a review decision;
- listing registered task metadata;
- creating and listing run/step attachments;
- retrieving recent workflow timing reports.

The API generally authorizes organization operations before delegating. Several queries and service loads currently use only a workflow/run ID after that authorization rather than including `OrgId` in the resource query.

A code-first gRPC workflow service and a separate runner project exist, but the gRPC task-success and task-failure methods are stubs. Actual task execution occurs in the server process through Runner and the InProc driver.

## Current behavioral constraints

The backend should presently be understood with these constraints:

- execution is single-cursor and intended to be linear;
- only Input, Task, and Pass participate in runtime dispatch;
- Fail and Group specifications are declarations without executable support;
- input value capture and group review are incomplete;
- executable graph validity is not enforced;
- execution loss fails the run without replay; plugin heartbeat enforcement, explicit retry policy, and attempt history are not implemented;
- secret resolution is not connected to stored secrets;
- output and variable template context is declared or detected but not populated;
- lifecycle commands do not carry command IDs or enforce idempotency;
- human commands require a running run but do not require the addressed step to be current;
- operational history is a current-state snapshot plus run data, not a transition event log.

These constraints and their consequences are assessed separately in the [workflow engine architectural review](../../../specs/workflow-engine-architecture-review.md).
