# Resource authorization audit and implementation plan

Started: 2026-09-29  
Status: Complete — 2026-09-30

## Objective

Close SignalR and HTTP resource authorization gaps while preserving the existing simplified membership model: login issues organization claims, and resource authorization checks those claims against the resource's actual organization.

The audit was read-only source inspection. The findings below have not yet been reproduced through integration tests. No application changes or live exploit requests were made during planning.

The [implementation handoff](./handoff.md) contains a copyable prompt. Keep execution status, validation, and review checkpoints in this document. Add a neighboring `retro.md` during implementation when there are actual lessons or follow-ups to record.

## Agreed decisions and scope

- Keep organization claims as the authorization source and organization-wide access for members. Reuse existing ASP.NET Core resource authorization handlers.
- Treat route IDs, headers, and submitted IDs as selectors, never as proof of resource ownership. Match the selected resource to the authorized organization.
- Validate related resources against the same organization, and against the same workspace or parent where the operation requires it.
- Scope personal execution and activity lists to the selected organization.
- Accept the existing claim freshness model. Membership changes affect newly issued or refreshed principals; an established SignalR connection can retain its original principal and group membership. Immediate session or connection revocation is outside this work.
- Do not add per-operation membership queries, per-user broadcast groups, membership migrations, new roles, sharing links, a membership-management UI, or a general authorization framework.
- Preserve draft/published behavior for authorized members. Editor read/write mode does not introduce a new permission tier.
- Treat callers authorized to update a document as trusted to submit that document's edits. The supported editor binds commit state to its document ID; defenses against handcrafted mismatched document/reference submissions are outside this authorization work.
- Preserve the separate SysAdmin area's access rules without adding a SysAdmin bypass to product resource authorization.
- Preserve trusted background job processing. Do not introduce ambient tenant query filters that disrupt cross-organization job processing.
- Use 401 for unauthenticated HTTP requests, 403 for an unauthorized organization scope, and 404 for missing or foreign resources within an authorized scope. ID-only resource endpoints should also avoid distinguishing missing from inaccessible resources. Use a stable resource-unavailable hub error.
- An explicit organization route must match the persisted resource organization even for a user with claims for both organizations. For header-scoped endpoints, use the authorized header selection. On endpoints with an explicit organization route, that route is authoritative; do not add a separate header requirement.

## Audit findings

| Finding | Evidence | Required result |
| --- | --- | --- |
| SignalR connection initialization bypasses denied subscription authorization | [DocHub.OnConnectedAsync](../../../server/src/Documents/DocHub.cs) calls subscription logic that silently returns on denial, then independently initializes the document | No document material or group membership before successful resource authorization |
| Commit replay looks up references globally | [DocService.Commit](../../../server/src/Documents/DocService.cs) can return another document's commit when given a handcrafted mismatched document/reference pair | Reviewed with the user; no change in the current trusted-editor scope. Continue authorizing the update against the persisted target document |
| File downloads lack resource authorization | [FilesController.GetFile](../../../server/src/Files/Controller.cs) loads by file ID and ignores route organization | Authorize the persisted blob and route relationship before starting the response |
| HTTP organization checks are disconnected from resource loads | [Orchestration controller](../../../server/src/Controllers/Orchestration.cs), [Documents controller](../../../server/src/Documents/Controller.cs), and [Runbooks controller](../../../server/src/Runbooks/Controller.cs) contain ID-only queries after authorizing a supplied organization | Bind every protected read and mutation to the authorized resource scope |
| Related rows can receive inconsistent ownership | Runbook creation retains an unchecked submitted parent ID; publication derives revision/publication ownership from an unmatched route organization | Validate parent relationships and derive ownership from validated persisted parents |
| Authorization wiring rejects legitimate operations | [FileCreateHandler](../../../server/src/Files/Authorization.cs) handles the wrong requirement; workspace list/create pass integers where handlers expect OrgKey and lack registrations | Positive and negative authorization cases both pass |
| Personal lists are not organization-scoped | Execution and activity queries filter by author/reviewer without the selected organization | Return only resources in the selected, authorized organization |

These bypasses generally require an authenticated caller and knowledge of a foreign resource ID. File download access does not currently require any organization membership. The execution review path additionally requires the assigned reviewer identity; preserve that rule when adding organization isolation.

The legacy [gRPC orchestration service](../../../server/src/Controllers/Orchestration.grpc.cs) is not mapped by [Program](../../../server/src/Program.cs). Do not report it as an active external exposure or expand this work to enable it.

## User involvement and review checkpoints

The user wants to be looped in on each authorization fix. Implement one coherent fix at a time, including its focused regression coverage. Do not complete several independent fixes and present them as one review checkpoint.

For each fix:

1. Explain the concrete gap, affected entry points, and intended behavior before editing. Proceed with that fix without an extra pre-edit permission question.
2. Implement the smallest complete correction and test both authorized success and unauthorized denial. Include related wiring or client changes only when needed to make that correction complete.
3. Update this work record with the files changed, actual test commands/results, limitations, and review status.
4. Show the user the completed, reviewable change: what was wrong, what changed, why it fits the claim model, and how it was validated.
5. Pause for the user's review before starting the next independent fix. Address feedback to the current fix first. If the user later asks for uninterrupted execution, follow that updated preference.

Parallelism below describes technical independence only. The user review cadence takes precedence; do not run ahead with parallel implementation agents.

## Implementation phases

### 1. Regression foundation and authorization wiring

Reuse [ServerIntegrationFixture](../../../test/src/Integration/WebApplicationFactory.cs) with real PostgreSQL. Establish users with A-only, B-only, both-organization, and no organization claims, plus unauthenticated requests. Claims are the tested authority; do not accidentally build tests around live membership queries.

Fix file-create authorization's incorrect requirement type. Separately fix workspace list/create resource arguments and missing handler registrations. Keep these as distinct user review checkpoints.

Relevant files:

- [Files/Authorization.cs](../../../server/src/Files/Authorization.cs): correct the create requirement handled by FileCreateHandler.
- [Workspaces/Controller.cs](../../../server/src/Workspaces/Controller.cs): use the resource type expected by list/create handlers.
- [Workspaces/WorkspacesFeature.cs](../../../server/src/Workspaces/WorkspacesFeature.cs): register required handlers.
- [Integration/WebApplicationFactory.cs](../../../test/src/Integration/WebApplicationFactory.cs): reuse the existing database and application fixture.

Acceptance: authorized uploads and workspace operations succeed; callers without the matching claim are denied. Verify the successful response path as well as the handler result.

### 2. SignalR authorization and client handling

Depends on phase 1's test foundation. Technically independent of phase 3, but implement sequentially for user review.

Make connection initialization, explicit Init, Subscribe, Sync, and Commit authorize the actual document before reading, joining groups, writing, or broadcasting. Reuse a local document authorization helper so connection setup cannot bypass the checks used by explicit hub methods. Denied connection initialization must terminate without sending content. Validate document IDs, nonnegative versions, and recognized modes consistently.

Keep document-level groups. Reconnect repeats resource authorization using the connecting principal. Do not add live database membership checks, recipient filtering, connection registries, or revocation timers.

Make commit submissions acknowledge server rejection and expose failures to the editor. Clean up old connections when switching documents. Include the client changes with the corresponding denial-handling fix or present them as their own checkpoint.

Relevant files:

- [Documents/DocHub.cs](../../../server/src/Documents/DocHub.cs): connection and method authorization, consistent errors, group admission, and broadcast safety.
- [Documents/Authorization.cs](../../../server/src/Documents/Authorization.cs): reuse the existing claim-based resource handler.
- [hub-client/HubClient.ts](../../../ui/src/hub-client/HubClient.ts): acknowledged commit invocation, errors, and reconnect behavior.
- [widgets/Editor/hooks.ts](../../../ui/src/widgets/Editor/hooks.ts): connection cleanup as document identity changes.
- [hub-client/HubClient.spec.ts](../../../ui/src/hub-client/HubClient.spec.ts): replace placeholder coverage with relevant behavior tests.

Acceptance: foreign document IDs disclose no content and cause no unauthorized writes or broadcasts. Authorized collaboration still works.

### 3. HTTP resource ownership

Depends on phase 1's test foundation. Split the surfaces below into individual fixes and user review checkpoints.

For organization-scoped routes, check the organization claim and load resources within that organization. For ID-only routes, authorize the persisted resource's organization. Header-scoped endpoints must constrain reads and mutations to the selected authorized organization. Pass organization scope into user-facing service methods whose internal resource loads currently ignore it, including locked mutation queries.

Cover:

- File downloads: authorize the blob and route organization before setting protected response headers or streaming bytes.
- Documents: material retrieval, publication, and attachment creation must authorize the actual document and derive attachment ownership from it.
- Workflows: reads and revision creation must constrain workflow/revision loads to the authorized organization.
- Executions: creation must use an in-scope workflow; reads, stop, responses, and reviews must load an in-scope run. Preserve assigned-reviewer checks.
- Runbooks: path and execution reads/lists must scope the selected runbook or execution; existing resource-authorized routes must also respect explicit route organization.
- Personal lists: execution and reviewer activity queries must include the selected organization.

Relevant files:

- [Files/Controller.cs](../../../server/src/Files/Controller.cs).
- [Documents/Controller.cs](../../../server/src/Documents/Controller.cs).
- [Controllers/Orchestration.cs](../../../server/src/Controllers/Orchestration.cs).
- [Services/Orchestration/OrchestrationService.cs](../../../server/src/Services/Orchestration/OrchestrationService.cs).
- [Runbooks/Controller.cs](../../../server/src/Runbooks/Controller.cs).

Acceptance: an organization A claim cannot authorize organization B's resources even with valid foreign IDs. Denied operations produce no file, database, or job side effects. Trusted runner callbacks and job checkout continue working.

### 4. Related-resource ownership

Depends on the corresponding phase 3 resource checks. A relationship correction may be included with its directly related endpoint fix; otherwise give it its own review checkpoint.

Reject explicitly supplied foreign parents or workspaces. Assign validated parent IDs instead of unchecked DTO values. Do not silently replace an explicitly invalid workspace with another workspace.

Derive workflow revision, publication, run, job, file, and attachment ownership from validated parents. Verify a step belongs to the selected execution. Scope recursive ancestor traversal at every level so existing malformed links cannot reveal another organization's resources.

Reuse the relationship validation in execution attachment handling and the organization-scoped queries in [SecretService](../../../server/src/Secrets/SecretService.cs) as local examples. Keep authorization at user entry points and ownership validation where resource relationships are established; do not introduce global EF tenant filters.

Relevant files:

- [Runbooks/Controller.cs](../../../server/src/Runbooks/Controller.cs): creation, parent/workspace validation, publication, and route relationships.
- [Runbooks/RunbookService.cs](../../../server/src/Runbooks/RunbookService.cs): execution and related resource consistency.
- [Services/Orchestration/OrchestrationService.cs](../../../server/src/Services/Orchestration/OrchestrationService.cs): workflow/run/job ownership.
- [Data/Extensions/Parentable.cs](../../../server/src/Data/Extensions/Parentable.cs): scope every recursive traversal step.

Include a read-only data check for existing mismatches in runbook parent organization/workspace, workflow revisions, publications, and document/file attachments. Report inconsistent records for deliberate repair; do not automatically guess their intended owner or mutate live data.

Acceptance: invalid relationships cannot be persisted or traversed across organizations, and failed requests leave no partial resources.

### 5. Complete verification and handoff

Depends on phases 2–4. Run focused tests with every fix; this phase closes gaps in the complete matrix and records the final results.

- Exercise valid own-org IDs, foreign IDs, nonexistent IDs, and mismatched parent/child IDs through HTTP and direct WebSockets.
- Test a user with claims for both organizations to verify explicit organization scoping still holds.
- Assert denied requests return no protected data and cause no database, file, or job side effects.
- Assert denied SignalR initialization sends zero Init/Commit payloads, and unauthorized subscriptions receive no later broadcasts.
- Test reconnect authorization and authorized collaboration behavior.
- Verify authorized collaboration, downloads/uploads, workspace list/create, execution, assigned reviews, and organization-scoped search still succeed.
- Verify client rejected-write handling, reconnect behavior, and cleanup on document switches.
- Manually check separate browser sessions for organizations A and B, including editing, reconnecting, file access, and execution actions.

Do not add an immediate-membership-revocation test expectation: that behavior was deliberately excluded from this claims-based MVP.

Run commands from the repository root, naming new authorization test classes so the filter actually discovers them:

- `dotnet test server/StepWise.Server.csproj -m:1 --filter 'FullyQualifiedName~Authorization'`
- `dotnet test test/StepWise.Server.Test.csproj -m:1 --filter 'FullyQualifiedName~Authorization'`
- `pnpm --dir ui test:run src/hub-client/HubClient.spec.ts`
- `pnpm --dir ui build`
- `git diff --check`

Use the available container runtime for the existing PostgreSQL integration fixture. If adding a .NET SignalR client to the [integration test project](../../../test/StepWise.Server.Test.csproj), test direct WebSockets through the test server's WebSocket factory rather than testing only hub methods in isolation. Record blocked checks honestly; zero discovered tests do not count as passing validation. Run neighboring regression tests appropriate to each changed feature.

## Execution tracking

| Work item | Status | Validation / user review |
| --- | --- | --- |
| Source audit and simplified claim-model agreement | Complete | Source inspection; user chose existing claim-based membership |
| Shared authorization regression fixture | Complete | PostgreSQL-backed A-only, B-only, both-organization, and no-organization test users; test principals receive claims without database memberships |
| File-create authorization wiring | Complete; user reviewed | 5 focused cases pass; authorized uploads return 200 and persist storage, denied uploads return 401/403 with no file or large-object rows |
| Workspace list/create authorization wiring | Complete; user reviewed | 10 focused cases pass; list/create accept matching claims, deny unmatched or unauthenticated callers, scope list results, and prevent denied create side effects |
| SignalR connection and method authorization | Complete; user reviewed | 11 focused cases pass over direct WebSockets; persisted-document authorization precedes initialization, group admission, reads, writes, and broadcasts; denials return a stable error and have no content, group, commit, or broadcast side effects |
| Cross-document commit replay isolation | Removed from scope after review | The supported client binds commits to its document, and authorized editors are trusted to submit document edits; target-document update authorization remains enforced in the hub |
| Client rejected-write and connection lifecycle handling | Complete | 6 focused UI tests pass; commits await server acknowledgement, unexpected terminal closures reach the editor alert, and disposed clients cannot report stale errors after a document switch |
| File download authorization | Complete; user reviewed | 7 focused cases pass; authorized claims receive file bytes, unauthorized route scopes return 401/403, and foreign or missing file IDs return 404 without protected headers or bytes |
| Document HTTP authorization and attachments | Complete; user reviewed | 10 focused cases pass; material, publication, and attachment operations bind the selected organization to the persisted document before reads, mutations, or storage |
| Workflow ownership checks | Complete; user reviewed | 8 focused cases pass; latest and explicit revision reads and locked revision creation constrain the persisted workflow revision to the authorized route organization |
| Execution creation authorization | Complete; user reviewed | 5 focused cases pass; execution creation resolves the workflow within the authorized route organization, and denials create no run or job |
| Individual execution read authorization | Complete; user reviewed | 5 focused cases pass; the header-selected organization constrains the run and related data lookup, and denials disclose no execution content or cause side effects |
| Execution stop authorization | Complete; user reviewed | 5 focused cases pass; both locked run queries use the authorized route organization, and denials leave run, task, and job state unchanged |
| Execution response and review mutations | Complete; user reviewed | 11 focused cases pass; locked response/review loads use the authorized organization, preserve assigned-reviewer enforcement, and leave execution state unchanged on denial |
| Execution attachment authorization | Complete; user reviewed | 9 focused cases pass; creation and listing validate execution/step ownership, derive stored ownership from the execution, and prevent storage or metadata side effects on denial |
| Runbook routes, relationships, paths, and execution reads | Complete | 8 focused cases pass; explicit routes bind runbooks and executions to the authorized organization, creation validates workspace/parent, and recursive paths remain scoped |
| Selected-organization personal lists | Complete | 6 focused cases pass; personal execution and review-activity queries constrain every result and join to the authorized header-selected organization |
| Related-resource ownership and ancestor traversal | Complete | Document/execution attachments, workflow revisions, runbook workspace/parent/publication/execution relationships, and recursive ancestors derive from or validate persisted parents |
| Read-only existing-data consistency check | Complete | Reusable SQL report checks runbook parent/workspace ownership, workflow revisions, publications, and document attachment/file ownership; active local PostgreSQL database returned zero mismatches without mutation |
| Complete verification and handoff | Complete | Server 51 passed/3 skipped; full integration 120 passed; UI 19 passed; production UI build and `git diff --check` passed. Direct HTTP and WebSocket integration tests cover the two-organization browser boundary; a separate interactive browser smoke test was not run because no runtime from this worktree was active |

Split rows further when a work item contains independent fixes. Record each completed fix and wait for its user review before moving on.

## Validation and review history

- Planning: read-only source audit completed; no application tests or live requests executed.
- User clarified that the existing organization claim model should be retained. The earlier proposals for database membership checks, per-user groups, and a membership migration were removed.
- User requested this work-folder plan and involvement in each authorization fix. Implementation will use the review checkpoints above.
- Checkpoint 1 — regression foundation and file-create authorization:
  - Added `test/src/Integration/AuthorizationTestContext.cs` to seed two organizations and four database-backed test users, and `test/src/Integration/AuthorizationTestAuthentication.cs` to issue test-only principals for A-only, B-only, both-organization, and no-organization claim sets. `test/src/Integration/WebApplicationFactory.cs` retains only the lifecycle and registration hooks. The seeded users have no `UserOrgMembership` rows so the tests exercise claims as the operation-time authority.
  - Changed `server/src/Files/Authorization.cs` so `FileCreateHandler` handles `FileCreateRequirement`, matching `FileOperations.Create`.
  - Changed `server/src/Files/Controller.cs` to generate the successful upload response with the required `orgId` and `fileId` route values. The end-to-end success test found that the old `id` value caused a 400 response after storage had already committed.
  - Added `test/src/Integration/FileCreateAuthorization.test.cs`. Matching A-only and both-organization claims receive 200 responses with persisted file and large-object rows. B-only and no-organization principals receive 403, and unauthenticated requests receive 401; every denied case asserts unchanged file and large-object counts and no row for the submitted filename.
  - Validation: `dotnet test test/StepWise.Server.Test.csproj -m:1 --filter 'FullyQualifiedName~FileCreateAuthorizationTests' --no-restore --logger 'console;verbosity=minimal'` — passed 5/5.
  - Neighboring validation: `dotnet test test/StepWise.Server.Test.csproj -m:1 --no-restore --filter 'FullyQualifiedName~Authorization|FullyQualifiedName~AuthControllerIntegrationTests|FullyQualifiedName~AuthInfoIntegrationTests' --logger 'console;verbosity=minimal'` — passed 9/9.
  - Limitations: this checkpoint covers file creation only. File download authorization and workspace list/create wiring remain separate review checkpoints.
  - Review feedback: renamed the misspelled `FileLisRequirement` to `FileListRequirement`; list and create remain distinct registered handlers.
  - Review status: approved; user requested the next checkpoint.
- Checkpoint 2 — workspace list/create authorization wiring:
  - Changed `server/src/Workspaces/Controller.cs` to pass `OrgKey` resources to the existing list/create handlers instead of raw integers.
  - Changed `server/src/Workspaces/WorkspacesFeature.cs` to register `WorkspaceListHandler` and `WorkspaceCreateHandler` alongside the existing per-workspace handler.
  - Corrected workspace creation's successful response to return the declared `WorkspaceDto` and supply `workspaceId` to `CreatedAtAction`. End-to-end coverage found that the old `id` route value returned 500 after the workspace had already been persisted.
  - Extended `test/src/Integration/AuthorizationTestContext.cs` with shared authorization-user lookup and added `test/src/Integration/WorkspaceAuthorization.test.cs`.
  - Matching A-only and both-organization claims can list and create in organization A. Lists contain only the explicit route organization. B-only and no-organization principals receive 403, and unauthenticated requests receive 401. Denied creates assert no matching workspace and unchanged workspace and item-container counts.
  - Validation: `dotnet test test/StepWise.Server.Test.csproj -m:1 --filter 'FullyQualifiedName~WorkspaceAuthorizationTests' --no-restore --logger 'console;verbosity=minimal'` — passed 10/10.
  - Neighboring validation: `dotnet test test/StepWise.Server.Test.csproj -m:1 --no-restore --filter 'FullyQualifiedName~Authorization|FullyQualifiedName~AuthControllerIntegrationTests|FullyQualifiedName~AuthInfoIntegrationTests|FullyQualifiedName~OpenApiIntegrationTests' --logger 'console;verbosity=minimal'` — passed 25/25.
  - Limitations: this checkpoint covers organization-scoped workspace list/create wiring only. SignalR and HTTP resource ownership fixes remain separate checkpoints.
  - Review feedback: moved authorization persona setup and the test authentication scheme out of `WebApplicationFactory.cs` into focused integration-support files. Validation after the refactor: `dotnet test test/StepWise.Server.Test.csproj -m:1 --filter 'FullyQualifiedName~Authorization' --no-restore --logger 'console;verbosity=minimal'` — passed 15/15.
  - Review status: approved; user requested the next checkpoint after reviewing the test-fixture organization.
- Checkpoint 3 — SignalR connection and method authorization:
  - Changed `server/src/Documents/DocHub.cs` so connection initialization and the explicit `Init`, `Subscribe`, `Sync`, and `Commit` methods load and authorize the persisted document through one helper before reading material, joining a document group, writing a commit, or broadcasting it.
  - Denied, missing, empty, and invalid document requests use the stable `Document is unavailable.` hub error for method invocations. Connection initialization validates the document ID, nonnegative version, and `read`/`write` mode, and terminates without sending document material or joining a group when validation or authorization fails.
  - Added `test/src/Integration/SignalRTestConnection.cs`, a focused direct-WebSocket SignalR test helper, and `test/src/Integration/DocHubAuthorization.test.cs`. The tests exercise the actual hub transport without expanding `test/src/Integration/WebApplicationFactory.cs` or adding a client package.
  - Authorized callers receive their own organization's material, can subscribe and sync, and can commit with the expected database row and group broadcast. A foreign-organization caller receives no material, cannot join the read group, creates no commit, and causes no write-group broadcast.
  - Validation: `dotnet test test/StepWise.Server.Test.csproj -m:1 --filter 'FullyQualifiedName~DocHubAuthorizationTests' --no-restore --logger 'console;verbosity=minimal'` — passed 11/11.
  - Neighboring validation: `dotnet test test/StepWise.Server.Test.csproj -m:1 --no-restore --filter 'FullyQualifiedName~Authorization|FullyQualifiedName~AuthControllerIntegrationTests|FullyQualifiedName~AuthInfoIntegrationTests' --logger 'console;verbosity=minimal'` — passed 30/30.
  - Limitations: client rejected-write handling and connection cleanup remain separate review checkpoints. This checkpoint does not add live membership checks or immediate connection revocation.
  - Review status: approved. During review, the user confirmed that the required boundary is authorization of the requested action against the persisted target document.
- Scope review — cross-document commit replay isolation:
  - Investigation confirmed that `ui/src/hub-client/HubClient.ts` binds commits from an editor instance to that client's document ID. Producing a mismatched document/reference pair requires a handcrafted client or a future client defect rather than a supported application flow.
  - The user confirmed that callers authorized to commit to a document are trusted to submit its edits. The proposed service-level reference ownership check and its tests were backed out as unnecessary for the current authorization scope.
  - The reviewed `DocHub.Commit` behavior remains: load the persisted target document, authorize `DocOperations.Update` against it, and only then call `DocService.Commit` and broadcast.
  - Validation after backout: `dotnet test test/StepWise.Server.Test.csproj -m:1 --filter 'FullyQualifiedName~DocHubAuthorizationTests' --no-restore --logger 'console;verbosity=minimal'` — passed 11/11.
  - Neighboring validation after backout: `dotnet test test/StepWise.Server.Test.csproj -m:1 --no-restore --filter 'FullyQualifiedName~Authorization|FullyQualifiedName~AuthControllerIntegrationTests|FullyQualifiedName~AuthInfoIntegrationTests' --logger 'console;verbosity=minimal'` — passed 30/30.
- Checkpoint 4 — file download authorization:
  - Changed `server/src/Files/Controller.cs` so `GetFile` first authorizes the explicit organization route with the existing `OrgOperations.Read` claim-based handler, then requires the persisted blob's organization to match that route, and finally authorizes `FileOperations.Read` against the blob itself.
  - All checks run before protected response headers are set or `FileSystem.ReadAsync` is called. An unauthorized organization scope returns 403, while missing and foreign file IDs within an authorized route return 404.
  - Added `test/src/Integration/FileDownloadAuthorization.test.cs`. Matching A-only and both-organization claims receive the stored media type and bytes. B-only and no-organization principals receive 403, unauthenticated requests receive 401, and a dual-organization caller cannot use organization A's route to retrieve organization B's file. Denied responses contain no protected media type or file bytes, and existing file and large-object rows remain intact.
  - Validation: `dotnet test test/StepWise.Server.Test.csproj -m:1 --filter 'FullyQualifiedName~FileDownloadAuthorizationTests' --no-restore --logger 'console;verbosity=minimal'` — passed 7/7.
  - Neighboring validation: `dotnet test test/StepWise.Server.Test.csproj -m:1 --no-restore --filter 'FullyQualifiedName~Authorization|FullyQualifiedName~AuthControllerIntegrationTests|FullyQualifiedName~AuthInfoIntegrationTests|FullyQualifiedName~OpenApiIntegrationTests' --logger 'console;verbosity=minimal'` — passed 43/43.
  - Limitations: this checkpoint changes only the file download entry point. Document, workflow, execution, and runbook HTTP resource ownership remain separate checkpoints.
  - Review status: approved; user requested the next authorization fix with minimal changes focused on the main gaps.
- Checkpoint 5 — document HTTP authorization and attachments:
  - Changed `server/src/Documents/Controller.cs` so material retrieval, publication, and attachment creation first authorize the selected route or header organization, then load a document whose persisted organization matches that selection, and finally apply the existing document `Read` or `Update` authorization handler to the entity.
  - Publication now calls the service only after the persisted document is authorized. Attachment creation validates the document before opening a transaction or storage and derives the file, attachment, and generated link organization from that document.
  - Added `test/src/Integration/DocumentHttpAuthorization.test.cs`. Authorized material reads return only the selected organization's document, authorized publication changes the intended snapshot, and authorized attachment upload persists consistently owned file, large-object, and attachment rows.
  - Unauthorized organization scopes return 403; a foreign document ID paired with an otherwise authorized route or header returns 404, including for a caller with claims for both organizations. Denied material reads disclose no marker, denied publications leave snapshots unpublished, and denied attachment uploads leave file, large-object, and attachment counts unchanged.
  - Validation: `dotnet test test/StepWise.Server.Test.csproj -m:1 --filter 'FullyQualifiedName~DocumentHttpAuthorizationTests' --no-restore --logger 'console;verbosity=minimal'` — passed 10/10.
  - Neighboring validation: `dotnet test test/StepWise.Server.Test.csproj -m:1 --no-restore --filter 'FullyQualifiedName~Authorization|FullyQualifiedName~AuthControllerIntegrationTests|FullyQualifiedName~AuthInfoIntegrationTests|FullyQualifiedName~OpenApiIntegrationTests' --logger 'console;verbosity=minimal'` — passed 53/53.
  - Limitations: this checkpoint changes only the three document HTTP entry points. Workflow, execution, runbook, and personal-list authorization remain separate fixes.
  - Review status: approved; user requested continued resource-authorization work after separately recording the operation-context idea for future work.
- Checkpoint 6 — workflow ownership:
  - Changed `server/src/Controllers/Orchestration.cs` so both latest and explicit workflow revision reads include the authorized route organization in their query. The locked query used to create a new revision now applies the same organization constraint.
  - New revisions copy `OrgId` from the matched persisted revision instead of treating the route value as ownership data. Workflow creation and execution paths were not changed in this checkpoint.
  - Added `test/src/Integration/WorkflowAuthorization.test.cs`. Matching organization claims can read latest and explicit revisions and create a new revision in the workflow's persisted organization. Unauthorized route scopes return 403, unauthenticated requests return 401, and foreign workflow IDs under an otherwise authorized route return 404, including for a caller with claims for both organizations.
  - Every denied update asserts that only the initial revision remains, covering the absence of unauthorized database side effects.
  - Validation: `dotnet test test/StepWise.Server.Test.csproj -m:1 --filter 'FullyQualifiedName~WorkflowAuthorizationTests' --no-restore --logger 'console;verbosity=minimal'` — passed 8/8.
  - Neighboring validation: `dotnet test test/StepWise.Server.Test.csproj -m:1 --no-restore --filter 'FullyQualifiedName~Authorization|FullyQualifiedName~AuthControllerIntegrationTests|FullyQualifiedName~AuthInfoIntegrationTests|FullyQualifiedName~OpenApiIntegrationTests' --logger 'console;verbosity=minimal'` — passed 61/61.
  - Limitations: this checkpoint covers workflow retrieval and the controller's revision-creation endpoint only. Execution creation and run mutations remain separate authorization fixes; runbook publication will validate its own related workflow when that entry point is addressed.
  - Review status: approved; the user requested the execution authorization work after confirming that trusted runner pickup must remain unaffected.
- Checkpoint 7 — execution creation authorization:
  - Changed `server/src/Services/Orchestration/OrchestrationService.cs` so `CreateExecution` resolves the latest workflow revision by both organization and workflow ID. Missing and foreign workflows return no run instead of reaching run initialization or job scheduling.
  - Changed `server/src/Controllers/Orchestration.cs` to translate that unavailable workflow result to 404 after the existing organization-claim authorization. `server/src/Runbooks/RunbookService.cs` preserves the trusted internal caller's invalid-relationship failure rather than accepting a nullable execution.
  - Added `test/src/Integration/AuthorizationTestWorkflows.cs` for focused workflow setup shared by execution and workflow authorization tests, keeping this support out of `WebApplicationFactory.cs`. Added `test/src/Integration/ExecutionCreateAuthorization.test.cs` with five cases.
  - Matching route and workflow ownership creates exactly one run and its task job. An authorized route paired with a foreign or missing workflow returns 404; an unmatched organization claim returns 403; and an unauthenticated request returns 401. Every denial asserts unchanged run and job counts.
  - Focused validation: `dotnet test test/StepWise.Server.Test.csproj -m:1 --filter 'FullyQualifiedName~ExecutionCreateAuthorizationTests|FullyQualifiedName~WorkflowAuthorizationTests' --no-restore --logger 'console;verbosity=minimal'` — passed 13/13.
  - Neighboring validation: `dotnet test test/StepWise.Server.Test.csproj -m:1 --no-restore --filter 'FullyQualifiedName~Authorization|FullyQualifiedName~AuthControllerIntegrationTests|FullyQualifiedName~AuthInfoIntegrationTests|FullyQualifiedName~OpenApiIntegrationTests' --logger 'console;verbosity=minimal'` — passed 66/66.
  - Runner validation: `dotnet test server/StepWise.Server.csproj -m:1 --no-restore --filter 'FullyQualifiedName~MonitorLoopTests' --logger 'console;verbosity=minimal'` — passed 4/4. The runner's cross-organization job pickup path remains unchanged; only user-facing execution creation now constrains its workflow lookup.
  - Limitations: this checkpoint covers execution creation only. Execution reads, stop, responses, reviews, attachments, and personal lists remain separate fixes.
  - Review status: approved; the user requested the next authorization fix.
- Checkpoint 8 — individual execution read authorization:
  - Changed `server/src/Controllers/Orchestration.cs` so the ID-only execution endpoint constrains its run query by the already authorized header-selected organization. Related run data is loaded only after an in-scope run is found.
  - Added `test/src/Integration/ExecutionReadAuthorization.test.cs`. A matching selected organization returns the execution. A dual-organization caller selecting organization A receives 404 for an organization B execution, a caller without the selected organization claim receives 403, an unauthenticated caller receives 401, and a missing execution returns 404.
  - Denial cases assert that the response does not contain the foreign workflow or author identity and that run, job, and run-data counts remain unchanged.
  - Focused validation: `dotnet test test/StepWise.Server.Test.csproj -m:1 --filter 'FullyQualifiedName~ExecutionReadAuthorizationTests|FullyQualifiedName~ExecutionCreateAuthorizationTests' --no-restore --logger 'console;verbosity=minimal'` — passed 10/10.
  - Neighboring validation: `dotnet test test/StepWise.Server.Test.csproj -m:1 --no-restore --filter 'FullyQualifiedName~Authorization|FullyQualifiedName~AuthControllerIntegrationTests|FullyQualifiedName~AuthInfoIntegrationTests|FullyQualifiedName~OpenApiIntegrationTests' --logger 'console;verbosity=minimal'` — passed 71/71.
  - Limitations: this checkpoint covers only the individual execution read endpoint. Personal execution/activity lists and execution stop, response, review, and attachment operations remain separate fixes.
  - Review status: approved; the user requested the next authorization fix.
- Checkpoint 9 — execution stop authorization:
  - Changed `server/src/Services/Orchestration/OrchestrationService.cs` so the stop operation scopes both its locking query and its full run load by the authorized route organization. Missing and foreign runs return without changing run, step, or job state.
  - Kept a separate unscoped wrapper around the shared locked-load implementation for trusted runner callbacks. The HTTP controller now passes the route organization to stop and maps an unavailable run to 404.
  - Added `test/src/Integration/ExecutionStopAuthorization.test.cs`. A matching organization can stop a task run, which fails the active task and removes its queued job. A dual-organization caller cannot stop an organization B run through organization A's route; unmatched claims receive 403, unauthenticated requests receive 401, and missing runs receive 404.
  - Denial cases compare the complete tested run status, task status, queued-job presence, and global run/job counts before and after the request.
  - Moved the shared task workflow definition into `test/src/Integration/AuthorizationTestWorkflows.cs` for use by execution creation and stop tests.
  - Focused validation: `dotnet test test/StepWise.Server.Test.csproj -m:1 --filter 'FullyQualifiedName~ExecutionStopAuthorizationTests|FullyQualifiedName~ExecutionCreateAuthorizationTests' --no-restore --logger 'console;verbosity=minimal'` — passed 10/10.
  - Neighboring validation: `dotnet test test/StepWise.Server.Test.csproj -m:1 --no-restore --filter 'FullyQualifiedName~Authorization|FullyQualifiedName~AuthControllerIntegrationTests|FullyQualifiedName~AuthInfoIntegrationTests|FullyQualifiedName~OpenApiIntegrationTests' --logger 'console;verbosity=minimal'` — passed 76/76.
  - Server validation: `dotnet test server/StepWise.Server.csproj -m:1 --no-restore --logger 'console;verbosity=minimal'` — passed 51, skipped 3, failed 0. The focused monitor-loop filter also passed 4/4.
  - Limitations: this checkpoint covers only stopping an execution. Bulk responses, reviews, attachments, and personal lists remain separate fixes.
  - Review status: approved; the user requested the next authorization fix.
- Checkpoint 10 — execution response and review authorization:
  - Changed `server/src/Services/Orchestration/OrchestrationService.cs` so bulk responses and reviews use the same organization-scoped locked run load introduced for stopping. Missing and foreign executions return before input state, review state, run data, or jobs can change.
  - Changed `server/src/Controllers/Orchestration.cs` to map unavailable executions to 404 for both the organization-routed bulk-response endpoint and the header-selected review endpoint.
  - Added `test/src/Integration/AuthorizationTestExecutions.cs` for focused execution setup and kept workflow shapes in `test/src/Integration/AuthorizationTestWorkflows.cs`, rather than expanding the application factory. Refactored stop setup to reuse the execution helper.
  - Added `test/src/Integration/ExecutionInputAuthorization.test.cs` with eleven cases. Matching scopes can submit an input and perform an assigned review. Foreign execution IDs return 404 even for a dual-organization user, unmatched organization selections return 403, unauthenticated requests return 401, and missing executions return 404.
  - The existing assigned-reviewer rule remains active: an organization-authorized but unassigned reviewer is rejected and the transaction leaves the run and input step unchanged. Its existing exception response behavior is deliberately unchanged in this authorization checkpoint.
  - Every denied response/review compares run status, step status, submitter and review fields, run/job counts, and run-data counts before and after the request.
  - Focused validation: `dotnet test test/StepWise.Server.Test.csproj -m:1 --filter 'FullyQualifiedName~ExecutionInputAuthorizationTests|FullyQualifiedName~ExecutionStopAuthorizationTests' --no-restore --logger 'console;verbosity=minimal'` — passed 16/16.
  - Neighboring validation: `dotnet test test/StepWise.Server.Test.csproj -m:1 --no-restore --filter 'FullyQualifiedName~Authorization|FullyQualifiedName~AuthControllerIntegrationTests|FullyQualifiedName~AuthInfoIntegrationTests|FullyQualifiedName~OpenApiIntegrationTests' --logger 'console;verbosity=minimal'` — passed 87/87.
  - Server validation: `dotnet test server/StepWise.Server.csproj -m:1 --no-restore --logger 'console;verbosity=minimal'` — passed 51, skipped 3, failed 0.
  - Limitations: execution and step attachments and personal execution/activity lists remain separate fixes.
  - Review status: approved; the user requested the next authorization fix.
- Checkpoint 11 — execution attachment authorization:
  - Source inspection corrected the initial checkpoint premise: attachment creation already checked execution and step ownership before storage. The remaining list endpoints trusted attachment columns without validating the persisted parent, and the creation/list paths had no focused regression coverage.
  - Changed `server/src/Controllers/Orchestration.cs` to use one local execution-resource lookup for attachment creation and listing. It binds the execution to the authorized route organization and, when supplied, requires the step to belong to that execution and organization. Missing, foreign, and mismatched parents now return 404.
  - Changed `server/src/Services/Orchestration/OrchestrationService.cs` so stored file and attachment ownership and the run ID are derived from the validated execution rather than repeated route values.
  - Corrected execution attachment download-link generation to provide the file route's actual `orgId` and `fileId` values. Authorized success coverage found that the old `id` value returned 400 after storage had already committed.
  - Added `test/src/Integration/ExecutionAttachmentAuthorization.test.cs` with nine cases. Matching execution and step attachment creation/listing succeeds with consistently owned file, large-object, and attachment rows. Foreign executions, missing executions, mismatched steps, unmatched claims, and unauthenticated creation are denied before storage with unchanged counts and no submitted filename.
  - List coverage includes a deliberately malformed attachment organization and a step from another execution. Both return 404 without disclosing file metadata or changing storage state.
  - Focused validation: `dotnet test test/StepWise.Server.Test.csproj -m:1 --filter 'FullyQualifiedName~ExecutionAttachmentAuthorizationTests' --no-restore --logger 'console;verbosity=minimal'` — passed 9/9.
  - Neighboring validation: `dotnet test test/StepWise.Server.Test.csproj -m:1 --no-restore --filter 'FullyQualifiedName~Authorization|FullyQualifiedName~AuthControllerIntegrationTests|FullyQualifiedName~AuthInfoIntegrationTests|FullyQualifiedName~OpenApiIntegrationTests' --logger 'console;verbosity=minimal'` — passed 96/96.
  - Server validation: `dotnet test server/StepWise.Server.csproj -m:1 --no-restore --logger 'console;verbosity=minimal'` — passed 51, skipped 3, failed 0.
  - Limitations: this checkpoint covers execution and step attachments only. Personal execution/activity lists and runbook ownership remain separate fixes.
  - Review status: approved. The user then requested uninterrupted completion of all remaining work while keeping each change focused and minimal.
- Checkpoint 12 — selected-organization personal lists:
  - Changed `server/src/Controllers/Orchestration.cs` so the personal execution query includes the authorized header-selected organization as well as the current author. It now eagerly loads the author, workflow, steps, inputs, and run data required by `ExecutionDto` on the successful path.
  - Changed reviewer activity to use `InputStep` rows scoped to the selected organization and to constrain both joined runbook-execution and runbook rows to that same organization.
  - Added `test/src/Integration/PersonalListAuthorization.test.cs`. A dual-organization user with executions and review activity in both organizations sees only the selected organization's rows. Unmatched selections return 403 and unauthenticated requests return 401 without protected IDs.
  - Focused validation: `dotnet test test/StepWise.Server.Test.csproj -m:1 --filter 'FullyQualifiedName~PersonalListAuthorizationTests' --no-restore --logger 'console;verbosity=minimal'` — passed 6/6.
  - Neighboring validation: `dotnet test test/StepWise.Server.Test.csproj -m:1 --no-restore --filter 'FullyQualifiedName~Authorization|FullyQualifiedName~AuthControllerIntegrationTests|FullyQualifiedName~AuthInfoIntegrationTests|FullyQualifiedName~OpenApiIntegrationTests' --logger 'console;verbosity=minimal'` — passed 102/102.
  - Review status: complete; proceeding directly to runbook authorization under the user's updated instruction.
- Checkpoint 13 — runbook routes and related-resource ownership:
  - Changed `server/src/Runbooks/Controller.cs` so explicit organization routes authorize that route first and load runbooks within it. Get, update, delete, move, path, execute, and publish return 404 for foreign IDs even when the caller has claims for both organizations.
  - Runbook creation now requires the explicitly supplied workspace to belong to the route organization instead of silently substituting a default workspace. An explicit parent must belong to that organization and workspace, and the stored parent ID is derived from the validated parent.
  - Execute and publish validate that the persisted document, workspace, and workflow relationships remain in the runbook organization. Publication loads the workflow revision within that organization and derives publication ownership from the validated runbook.
  - Runbook-execution get/list queries constrain the runbook-execution row, underlying run, and runbook to the route organization. Listing first validates the selected runbook rather than returning an ambiguous empty list for a foreign ID.
  - Added a scoped ancestor overload in `server/src/Data/Extensions/Parentable.cs` and used organization plus workspace scope for runbook path and move traversal. A deliberately malformed foreign parent is not traversed or returned.
  - Updated `OrchestrationService.CreateWorkflowRevision` so its service-level locked query also includes the supplied organization and the new revision derives ownership from the matched revision.
  - Added `test/src/Integration/AuthorizationTestRunbooks.cs` and `test/src/Integration/RunbookAuthorization.test.cs`. Eight cases cover authorized CRUD/path/publish/execute/execution-read behavior, foreign route IDs, invalid explicit workspace and parent relationships with no partial rows, malformed ancestors, 401/403 behavior, and denied mutations with unchanged runbook/publication/revision/run state.
  - Focused validation: `dotnet test test/StepWise.Server.Test.csproj -m:1 --filter 'FullyQualifiedName~RunbookAuthorizationTests' --no-restore --logger 'console;verbosity=minimal'` — passed 8/8.
  - Neighboring validation: `dotnet test test/StepWise.Server.Test.csproj -m:1 --no-restore --filter 'FullyQualifiedName~Authorization|FullyQualifiedName~AuthControllerIntegrationTests|FullyQualifiedName~AuthInfoIntegrationTests|FullyQualifiedName~OpenApiIntegrationTests' --logger 'console;verbosity=minimal'` — passed 110/110.
  - Validation note: an attempted `SemanticIndexingIntegrationTests` filter discovered zero tests because that is not the suite's class name; it is not counted as validation. Complete integration verification remains in the final checkpoint.
  - Review status: complete; proceeding directly to remaining client handling and consistency verification.
- Checkpoint 14 — SignalR client rejection and lifecycle handling:
  - Changed `ui/src/hub-client/HubClient.ts` so commits use `invoke` rather than fire-and-forget `send`. Server rejection now rejects the returned promise and is reported through one error callback; connection-start, synchronization, and incoming-commit failures use the same path.
  - Changed `ui/src/widgets/Editor/hooks.ts` so cleanup depends on the concrete editor and hub-client instances. A document/version or mode change destroys the old editor and stops its old SignalR connection instead of leaving cleanup dependent on an incomplete hand-maintained dependency list.
  - Changed `ui/src/widgets/Editor/Editor.tsx` to show collaboration failures in an editor alert and clear the alert when document identity changes.
  - Replaced the placeholder `ui/src/hub-client/HubClient.spec.ts` with four tests covering acknowledged commit invocation and rejection reporting, connection rejection, document/mode connection identity, and connection shutdown.
  - Validation: `pnpm --dir ui test:run src/hub-client/HubClient.spec.ts` — passed 4/4.
  - Build validation: `pnpm --dir ui build` — passed. Vite reported only its existing sourcemap and large-chunk warnings.
  - Review status: complete; proceeding directly to the read-only consistency audit.
- Checkpoint 15 — existing-data consistency audit:
  - Added `specs/work/2026-09-29-resource-authorization/consistency-audit.sql`, a read-only report for ownership relationships protected by this work item.
  - The report identifies cross-organization or cross-workspace runbook parents, runbooks assigned to another organization's workspace, workflow revisions whose organization differs from their workflow, publication links whose runbook/document/workflow revision belongs to another organization, and document attachments whose document or file belongs to another organization.
  - The report emits the mismatched resource IDs, both organization IDs, and relationship context. It deliberately contains no repair statements because the intended owner cannot be inferred safely.
  - Validation: executed with `psql -v ON_ERROR_STOP=1` against the active local PostgreSQL integration database — completed successfully with zero inconsistent rows and no data changes.
  - Review status: complete; proceeding directly to complete regression verification.
- Checkpoint 16 — complete regression verification and handoff:
  - Server validation: `dotnet test server/StepWise.Server.csproj -m:1 --no-restore --logger 'console;verbosity=minimal'` — passed 51, skipped 3, failed 0.
  - Full integration validation: `dotnet test test/StepWise.Server.Test.csproj -m:1 --no-restore --logger 'console;verbosity=minimal'` — passed 120/120. This includes the complete authorization matrix plus neighboring integration coverage, using real PostgreSQL and direct WebSockets for SignalR.
  - UI validation: `pnpm --dir ui test:run` — passed 17/17 across 6 files.
  - Production UI build: `pnpm --dir ui build` — passed. Vite reported only its existing sourcemap and large-chunk warnings.
  - Repository validation: `git diff --check` — passed.
  - Scope verification found no new membership migrations, roles, per-operation membership queries, per-user SignalR groups, or immediate-revocation infrastructure. Trusted runner callbacks retain their unscoped internal execution-load path.
  - A separate interactive two-browser smoke test was not run because no application runtime from this worktree was active. The same A/B isolation, reconnect, authorized collaboration, download/upload, workspace, execution, and denied-side-effect boundaries are exercised through the PostgreSQL-backed HTTP and direct-WebSocket integration suite.
  - Review status: implementation complete and ready for final user review.
- Review follow-up — SignalR client closure lifecycle:
  - Review found that a successful SignalR protocol handshake can resolve `start()` before server-side document authorization finishes. A later clean server closure therefore bypassed the startup rejection handler, particularly in read mode where no synchronization invocation follows startup.
  - `HubClient` now reports unexpected terminal closure through the existing collaboration-error callback. Intentional cleanup marks the client disposed before stopping it, so canceled invocations and close callbacks from an old document cannot populate the new document's error alert.
  - Added two focused tests covering a clean terminal close after successful startup and intentional cleanup with a pending commit invocation.
  - Focused validation: `pnpm --dir ui test:run src/hub-client/HubClient.spec.ts` — passed 6/6.
  - Full UI validation: `pnpm --dir ui test:run` — passed 19/19 across 6 files.
  - Production UI build: `pnpm --dir ui build` — passed with only the existing sourcemap and large-chunk warnings.
  - Scope remained client-only; server authorization, reconnect policy, and editor connection-state UI were unchanged.
