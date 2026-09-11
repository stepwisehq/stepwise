# Workflow engine

Status: current implementation  
Documented: 2026-09-10  
Primary scope: `server/src/Orchestration`  
Supporting scope: backend orchestration services and controllers, EF Core persistence, the runner and job queue, shared contracts, and runbook integration  
Out of scope: frontend architecture and behavior

## Purpose

The workflow engine turns a versioned workflow definition into a durable execution. Workflows can be managed and started through the orchestration API, and each runbook also owns a workflow that is executed with a snapshot of the runbook's published document. The engine coordinates immediate JSON transformations, human wait points, and named backend tasks while retaining the selected workflow revision and runtime state needed to resume later.

The engine is currently a linear, single-cursor interpreter. A workflow chooses one starting step, and each nonterminal step names one next step. A run advances through that chain until it succeeds, fails, or reaches work that must be completed externally.

The implemented architecture centers on:

- executing the exact workflow revision selected when a run starts;
- transforming JSON data between steps;
- pausing for a human submission marker or individual-user review;
- scheduling a task plugin and resuming with its result;
- rendering JSONPath expressions and Fluid templates into task and Pass step data;
- persisting run, step, timing, error, attachment, and inter-step data state;
- serializing concurrent commands against a run and distributing task work between workers.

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
    Job --> Worker[MonitorLoop]
    Worker --> Plugin[ITask plugin]
    Plugin -->|result| Service
    Service --> Run
    Run --> State
```

The major backend responsibilities are divided as follows:

- [`WorkflowSpec`](../server/src/Orchestration/WorkflowSpec.cs) defines the serialized workflow language and data-rendering settings.
- [`BuilderExtensions`](../server/src/Orchestration/Run/Builder.cs) materializes one runtime step per definition step and maps configured reviewer names through a supplied build context.
- [`Run`](../server/src/Orchestration/Run/Run.cs) owns the execution cursor, transition loop, run status, and inter-step data creation.
- [`Step`](../server/src/Orchestration/Run/Step.cs) and its subclasses own type-specific waiting and completion rules.
- [`OrchestrationService`](../server/src/Services/Orchestration/OrchestrationService.cs) is the persistence and command boundary. It loads and locks aggregates, invokes them, and translates run reports into job changes.
- [`EntityConfiguration`](../server/src/Orchestration/EntityConfiguration.cs) maps workflow revisions, runs, runtime steps, inputs, and run data to EF Core.
- [`JobService`](../server/src/Services/Job/JobService.cs) persists task work and checks it out with PostgreSQL row locking.
- [`MonitorLoop`](../server/src/Runner/MonitorLoop.cs) polls for task workloads, activates task plugins, and submits task results.
- [`OrchestrationController`](../server/src/Controllers/Orchestration.cs) exposes workflow, run, response, review, attachment, and reporting endpoints.
- [`RunbookService`](../server/src/Services/Runbook/RunbookService.cs) starts a workflow run together with a snapshot of a runbook's published document.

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

### Starting a run

`OrchestrationService.CreateExecution` loads the latest workflow revision, resolves users referenced by input-step reviews, builds a `Run`, and invokes `Run.Execute`. This first invocation selects `StartAt` and continues until it reaches a hold or terminal result.

Runbook execution wraps this operation with a snapshot of the published runbook document and stores the workflow ID and revision used by the resulting `RunbookRun`.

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

`Run.Execute` is therefore not a resident workflow process. It is a short-lived interpreter invocation. Durable state in PostgreSQL is the continuity between invocations.

### Pass steps

A Pass step is always satisfiable. It selects input, optionally renders `Parameters`, optionally replaces that result with its fixed `Result`, applies the output shaping settings, and then either continues or succeeds. Consecutive Pass steps execute within the same call to `Run.Execute`.

### Input and review steps

An Input step evaluates separate submission and review conditions. With neither declared inputs nor review, it waits for a response, which currently records only the submitter and submission time. With an individual-user review and no declared inputs, the review alone satisfies the step; it records the decision, reviewer, and review time, and a rejection fails the run.

The definition and persistence models contain typed input concepts, but the builder throws for every declared input specification and the response method ignores the submitted value dictionary. Consequently, empty submission markers and individual-user reviews are the only working human interactions. Group review is represented in the model but is neither resolved by the production build path nor accepted by the review check. Although `InputStepSpec` declares the same transformation-shaped properties as Task and Pass, it does not implement the renderer interfaces, so those properties have no runtime effect.

### Task steps

A Task step holds until `HandleTaskResult` sets its output and completion flag. When the run first enters the step, `RunReport.ScheduledTasks` includes it. `OrchestrationService` converts that intent into a `Job` keyed by runtime step ID.

`MonitorLoop` polls once per second. `JobService.Checkout` selects visible rows using `FOR UPDATE SKIP LOCKED`, assigns a new reservation token, and moves visibility 30 seconds into the future. The monitor then:

1. joins the job to its runtime step, input data, and run;
2. creates a claims principal for the run author;
3. resolves the named plugin through `TaskRegistry`;
4. renders task parameters;
5. executes `ITask.Execute`;
6. submits the result with the run ID and reservation token.

Completion reloads and locks the run, finds the task step with that token, applies success or failure data, resumes execution, deletes the job row, and persists the new state. Exceptions before completion leave the job in place; it becomes visible again when the 30-second lease expires. There is no explicit retry policy, attempt limit, attempt history, or lease renewal.

For a nonterminal Task step, output rendering determines the data passed to the next step. For a terminal Task step, the current implementation stores the raw task output as terminal run data and bypasses the rendered output.

### Human commands and stop

Bulk response and review endpoints reload the run under `FOR UPDATE`, mutate the addressed step, resume execution, translate its report into job operations, and save in one transaction. Stop reloads the run under the same lock, marks running steps and the run failed, deletes task jobs, and saves. These command paths do not currently reject already-terminal runs or enforce that the addressed human step is the current step.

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

## Transactions and concurrency

Run-changing service methods open a transaction when the caller has not already supplied one. They acquire a PostgreSQL row lock on the run ID before loading the full aggregate. This serializes concurrent response, review, task-result, and stop commands for the same run.

Job checkout uses `FOR UPDATE SKIP LOCKED`, allowing concurrent workers to claim different visible rows. A reservation token is copied onto the task step and must be presented when its result is applied. Visibility acts as a 30-second lease; expired, undeleted jobs become eligible for checkout again.

Most resume operations save run state and job changes within the same transaction. Direct execution creation schedules emitted jobs before attaching and saving the new run, unless an outer operation such as runbook execution has already opened a transaction.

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

A code-first gRPC workflow service and a separate runner project exist, but the gRPC task-success and task-failure methods are stubs. Actual task execution currently occurs in the server process through `MonitorLoop`.

## Design philosophy

### Workflow as data

Definitions are polymorphic JSON rather than executable application code. This separates authoring, transport, revision history, and inspection from task implementations.

### Versioned definition, mutable run

Workflow updates append revisions by convention. A run pins one revision and stores mutable execution state separately, keeping later definition edits from changing an in-flight run.

### Advance until an external boundary

Each step returns a small command and the run owns the cursor. Immediate steps execute synchronously; human and task steps persist a wait. External events re-enter the same aggregate.

### Persist coordination, isolate external effects

The state machine emits task scheduling intent instead of running task plugins itself. The orchestration service and job queue own persistence, while the monitor owns plugin execution. This keeps external task execution out of step transition logic.

### Cohesive domain model

Behavior lives directly on `Run` and `Step` entities, with EF Core mapping those entities rather than wrapping them in repositories. The implementation favors locality and a small domain vocabulary over additional service or interface layers.

## Current behavioral constraints

The backend should presently be understood with these constraints:

- execution is single-cursor and intended to be linear;
- only Input, Task, and Pass participate in runtime dispatch;
- Fail and Group specifications are declarations without executable support;
- input value capture and group review are incomplete;
- executable graph validity is not enforced;
- task delivery uses a fixed visibility lease with implicit redelivery, but no heartbeat, explicit retry policy, attempt history, or idempotency record;
- secret resolution is not connected to stored secrets;
- output and variable template context is declared or detected but not populated;
- lifecycle commands do not carry command IDs or enforce idempotency;
- mutating commands do not require a running run, and human commands do not require the addressed step to be current;
- operational history is a current-state snapshot plus run data, not a transition event log.

These constraints and their consequences are assessed separately in the [workflow engine architectural review](workflow-engine-architecture-review.md).
