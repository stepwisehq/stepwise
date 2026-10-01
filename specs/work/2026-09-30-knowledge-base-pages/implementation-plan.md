# Implementation plan: Knowledge base pages and publications

Status: Ready for implementation; application code unchanged during planning.

The [work record](README.md) owns scope, phase status, and actual validation results. This plan captures the researched implementation approach and the user's subsequent decisions. Follow [AGENTS.md](../../../AGENTS.md) and [server feature conventions](../../server-feature-conventions.md).

## Outcome and boundaries

Generalize the navigable Runbook container into Page. Ordinary documents and executable runbooks share one Knowledge tree, editor, and search experience. A runbook is a Page with an explicitly associated workflow; do not introduce a separate Runbook wrapper or independently mutable type field. Doc remains reusable rich-text infrastructure. PagePublication owns the immutable released document snapshot and optional workflow revision.

Target a fresh database. Existing-data preservation, migration backfills, historical publication matching, legacy table mappings, and migration-specific reindexing are unnecessary. Every new page execution references a publication. Use clean Page naming and update first-party API callers together; retain the existing browser URL shape without a separate legacy API layer.

Preserve existing authoring, prepublication content, hierarchy, authorization, and hard-delete behavior. Creation currently opens the working draft in edit mode; opening existing content normally enters reading mode. Do not introduce a new unpublished-page visibility or search policy. The required behavior change is that released reading and page execution resolve one recorded revision set.

Keep EF migrations for fresh-schema creation. Regenerating the initial migration after the model settles is an option, not a prerequisite or an instruction to reset an existing database.

Out of scope: archival, new permissions, document/runbook conversion, multiple workflows per page, folders/collections, publication-history or rollback UI, generic resource manifests, editor rewrites, workflow-engine redesign, and search-ranking changes. Defer All/Docs/Runbooks filters.

## Research findings to carry forward

- The shipped frontend is React, MobX, Tiptap, and React Aria. Extend it; do not introduce a new Blazor/Fluent frontend for this feature.
- Existing `RunbookPublication` already records document/workflow revision pairs. Reuse its structural role; preserving its existing rows is unnecessary.
- `PublishRunbook` compiles workflow steps from document content. Preserve this behavior rather than switching publication to the latest independent workflow-editor definition.
- `RunbookService.Execute` currently selects the latest published document and latest workflow separately. Replace that selection with one publication reference.
- `DocService.GetDoc` overloads version zero as “latest,” although snapshot zero is valid. Exact publication reads need unambiguous semantics through HTTP, SignalR, and client caches.
- Workflow ownership currently includes an organization but no workspace. Preserve that model; enforce Page/Doc organization and workspace consistency and workflow organization consistency.
- `WorkflowSync` is registered broadly and lacks scoped listener cleanup. Published reading and ordinary documents must not activate draft-workflow synchronization.
- Search already separates metadata-only updates from published body indexing and rolls publication back when embedding fails. Preserve both behaviors.
- Deletion currently hard-deletes the container and search data, cascading publication and runbook-execution-link records. It does not explicitly delete the underlying Doc, Workflow, or orchestration Run. Preserve this behavior when adding reference constraints.

## Phase 1 — Page model and fresh database

Dependencies: none. Establish the model before dependent API/UI work.

1. Generalize Runbook into Page with existing identity, title, scope, hierarchy/rank, content, author, and timestamps. Make the workflow association optional and add `CurrentPublicationId`.
2. Generalize the publication entity with explicit `PageId`, `DocId`, `DocVersion`, nullable `WorkflowId`/`WorkflowRevision`, and publisher/time fields. Keep publications immutable after insertion.
3. Make every page execution reference its publication and resolve released resources through it. Do not add nullable legacy publication links. Preserve the existing orchestration Run relationship and external execution experience.
4. Configure foreign keys to exact document snapshots and workflow revisions, paired workflow nullability, and a current-publication relationship that cannot point to another page's release. Enforce resource association and scope consistency at the relevant service/database boundaries.
5. Retain referenced revisions while publications exist. Preserve page hard-delete cleanup, including handling the current-publication relationship so it does not introduce a deletion cycle or restrictive-FK failure.
6. Generalize page-owned full-text records and model registration. Keep feature composition explicit in Program and the shared DbContext, with mappings owned by the feature.
7. Generate the schema migration and review it against the intended fresh model. After model stabilization, either retain incremental migrations or consolidate into a regenerated initial migration. Do not rewrite old migrations merely to rename historical CLR symbols.

Starting points: [Runbook.cs](../../../server/src/Runbooks/Runbook.cs), [RunbooksFeature.cs](../../../server/src/Runbooks/RunbooksFeature.cs), [DbContext.cs](../../../server/src/Data/DbContext.cs), [migrations](../../../server/src/Data/Migrations), and [model snapshot](../../../server/src/Data/StepWiseDbContextModelSnapshot.cs). Update generated model artifacts if the active build/runtime uses them.

Completion check: create an empty PostgreSQL database through migrations and exercise both page types, valid/invalid publication references, execution references, and deletion. No old-data migration fixtures are required.

## Phase 2 — Atomic publication and exact execution

Depends on phase 1.

1. Move publication coordination from the controller into the page service. Keep controllers focused on request validation and authorization.
2. In one transaction: capture the document snapshot; for runbooks, compile its step content and create a workflow revision; insert the publication with actor/time; advance the current pointer; update published search content. Ordinary documents skip workflow operations entirely. Explicitly save all release state before committing.
3. Serialize publication against competing writers using stable rows and consistent locking. Centralize workflow-revision allocation shared by publication and workflow editing; locking only the previous latest revision is insufficient for reliable concurrent allocation.
4. Add exact-snapshot material loading that can address snapshot zero and never implicitly loads later commits. Keep generic working-document APIs available to other Doc consumers.
5. Resolve one publication when executing a Page, load its pinned workflow revision, and create the execution referencing that publication. Reject documents and pages without an executable publication. Standalone workflow execution retains its existing semantics.
6. Ensure page-owned content cannot bypass PagePublication through the low-level Doc publish endpoint. Retain low-level document facilities for other consumers without making every Doc a Page.
7. On repeated publication, preserve earlier publications and executions. On validation, persistence, or indexing failure, leave the current release and search state unchanged.

Starting points: `PublishRunbook` in [Controller.cs](../../../server/src/Runbooks/Controller.cs), `Execute`/`IndexRunbook` in [RunbookService.cs](../../../server/src/Runbooks/RunbookService.cs), [DocService.cs](../../../server/src/Documents/DocService.cs), [Documents controller](../../../server/src/Documents/Controller.cs), [OrchestrationService.cs](../../../server/src/Services/Orchestration/OrchestrationService.cs), and workflow editing in [Orchestration.cs](../../../server/src/Controllers/Orchestration.cs).

Completion check: exact snapshot-zero reads, later draft/workflow changes, repeated publication, publication/workflow-edit concurrency, failed-index rollback, and stable earlier executions. Create all history in the test itself.

## Phase 3 — Shared APIs, capabilities, and generated contracts

Depends on phases 1–2. Freeze the DTOs before phases 4–5 proceed independently.

1. Generalize existing CRUD, path, movement, publication, search, and execution endpoints around Pages. Update first-party callers together rather than maintaining parallel CRUD pipelines or legacy API adapters.
2. Support document/runbook creation as a request choice. Both create a Page and Doc; only runbooks create a workflow. Derive type/capability in DTOs instead of persisting another mutable discriminator.
3. Expose working associations separately from current-publication references. Preserve the existing browser path structure when changing route-parameter terminology.
4. Reuse organization authorization, Page/Doc workspace checks, rank/container infrastructure, cycle checks, and nesting limits. Do not add new permissions or workflow workspace ownership.
5. Enforce ordinary-document content restrictions in `DocService.Commit` after applying/rebasing the candidate changes and before saving. Reject both `swStep` and legacy `workflowStep` nodes for Docs backing Pages without workflows; also validate at publication. This covers paste and direct SignalR calls without restricting unrelated Docs.
6. Give rejected content a usable error path through the existing editor/SignalR handling. Hide invalid insertion commands in the UI in phase 4, but keep server validation authoritative.
7. Refresh the OpenAPI snapshot and regenerate the client using the existing pinned AutoRest configuration. Do not hand-edit generated contracts.

Starting points: [Controller.cs](../../../server/src/Runbooks/Controller.cs), [RunbookDto.cs](../../../server/src/Runbooks/RunbookDto.cs), [Authorization.cs](../../../server/src/Runbooks/Authorization.cs), [DocService.cs](../../../server/src/Documents/DocService.cs), [DocHub.cs](../../../server/src/Documents/DocHub.cs), [AutoRest configuration](../../../ui/autorest.md), [OpenAPI snapshot](../../../ui/autorest.json), and [generated client](../../../ui/src/client/gen).

Completion check: document creation without a workflow, both kinds of mixed nesting, access boundaries, ordinary-document execution rejection, and workflow-block rejection over actual write paths. Verify generated contracts match the running API.

## Phase 4 — Knowledge navigation and shared editor

Depends on phase 3; can run in parallel with phase 5.

1. Generalize workspace/store state to Pages. Keep working references and publication references distinct: Read uses the current publication, Write uses working content, Execute uses its execution publication. Preserve existing prepublication behavior without inventing a release.
2. Documents must neither load workflows nor fetch execution history. Clear stale workflow/execution views when switching from runbooks to ordinary documents. Refresh publication metadata after publishing before returning to Read.
3. Preserve new-item creation opening in Write mode. Derive the target workspace from active context instead of the current hard-coded workspace ID.
4. Rename navigation to Knowledge, provide New document/New runbook, and show restrained type icons. Reuse the existing tree, drop operations, and item actions.
5. Give ordinary documents breadcrumb, title, content, and Edit; retain Publish in edit mode. Gate Run, Workflow, insights/summary/activity views, and panel allocation by capability and mode. Hiding a panel's contents must not leave empty reserved space.
6. Carry exact document selection through the HTTP material request, cache keys, editor recreation, and SignalR Init. Pinned readers must not briefly load draft content or consume draft commits. Treat exact version zero distinctly from latest.
7. Enable workflow insertion and synchronization only where supported. Scope `WorkflowSync` to the active working runbook, dispose listeners, and preserve step rendering for published runbooks. Do not share mutable draft-workflow instances with pinned readers in a way that changes released rendering.
8. Reuse images, attachments, links, tables, code content, and the rest of the editor. Keep styles in their existing ownership boundaries.

Starting points: [WorkspaceCtx.ts](../../../ui/src/stores/WorkspaceCtx.ts), [Runbook.ts](../../../ui/src/stores/Runbook.ts), [Workflow.ts](../../../ui/src/stores/Workflow.ts), [DocStore.ts](../../../ui/src/stores/DocStore.ts), [HubClient.ts](../../../ui/src/hub-client/HubClient.ts), [routes.ts](../../../ui/src/routes.ts), [RunbookList](../../../ui/src/components/widgets/RunbookList), [content shell](../../../ui/src/screens/shell/runbookContent), [Editor.tsx](../../../ui/src/widgets/Editor/Editor.tsx), [FormatBar.tsx](../../../ui/src/widgets/Editor/FormatBar.tsx), and [WorkflowSync.ts](../../../ui/src/editor/extensions/WorkflowSync.ts).

Completion check: focused workspace/editor tests for publication references, mode transitions, and runbook-to-document switching. Browser inspection confirms no workflow/execution requests for documents and no draft flashes in published reading.

## Phase 5 — Unified published-content search

Depends on phase 3; can run in parallel with phase 4.

1. Generalize full-text and semantic candidate queries through Page ownership, preserving exclusion of arbitrary Docs.
2. Index released body content from the current publication and ensure indexed snapshot identity agrees with the selected release. Keep metadata-only rename behavior; do not add a new unpublished-title visibility policy.
3. Preserve organization scoping, reciprocal-rank fusion, deterministic ordering, semantic timeout/fallback, cancellation, and encoded/sanitized previews.
4. Return a derived document/runbook indicator and render it in unified search results. Defer filtering controls.
5. Keep body-index replacement and publication advancement atomic. No old-data reindex/backfill or background indexing framework is needed.

Starting points: [RunbookService.cs](../../../server/src/Runbooks/RunbookService.cs), [RunbookSearchService.cs](../../../server/src/Runbooks/RunbookSearchService.cs), and [RunbookSearch.tsx](../../../ui/src/components/widgets/RunbookSearch/RunbookSearch.tsx).

Completion check: find both types, exclude unrelated Docs/other organizations, keep draft body edits out of released results, and preserve old results on failed republish. Retain unchanged search algorithm tests.

## Phase 6 — Integrated validation and handoff

Depends on all previous phases. Run focused checks throughout implementation, then validate the combined result.

### Automated checks

- Reuse [ServerIntegrationFixture and AspirePostgres](../../../test/src/Integration/WebApplicationFactory.cs) for real PostgreSQL behavior, transaction rollback, constraints, and fresh-schema creation.
- Extend/adapt [RunbookAuthorization.test.cs](../../../test/src/Integration/RunbookAuthorization.test.cs), [DocHubAuthorization.test.cs](../../../test/src/Integration/DocHubAuthorization.test.cs), and [SemanticIndexing.test.cs](../../../test/src/Integration/SemanticIndexing.test.cs). Place focused new publication tests alongside the appropriate existing tests.
- Preserve the behavioral coverage in [RunbookSearchService.test.cs](../../../server/src/Runbooks/RunbookSearchService.test.cs) and extend [RunbookList.spec.ts](../../../ui/src/components/widgets/RunbookList/RunbookList.spec.ts) for mixed types. Add focused workspace/editor tests for optional workflows and pinned reading.
- Run `dotnet build StepWise.sln -m:1`, focused `dotnet test server/StepWise.Server.csproj -m:1 --filter ...` unit checks, and relevant `dotnet test test/StepWise.Server.Test.csproj -m:1 --filter ...` integration suites using the final class names. Include publication, authorization, DocHub, OpenAPI, and semantic-indexing coverage affected by the change.
- Run `pnpm --dir ui test:run`, `pnpm --dir ui build`, and `pnpm test:e2e:typecheck`. Run the relevant `pnpm test:e2e` journeys against an isolated stack following the [Playwright instructions](../../../StepWise.Playwright/README.md); the suite attaches to an existing app and does not own its lifecycle.
- If the initial migration is regenerated, include every required extension, index, and constraint from the final model and validate the entire schema from an empty PostgreSQL database.

Avoid exhaustive tests for mechanical renames or trivial CRUD. Test publication history with new data, not legacy migration scenarios. Record exact commands, results, and any environmental limits in the work record.

### Product acceptance walkthrough

1. Create Production infrastructure as an ordinary document in the active workspace. Confirm no workflow is created or requested.
2. Create Restart the API as a runbook beneath it. Exercise mixed movement, ordering, renaming, and direct navigation using the existing URL shape.
3. Author and publish both. Confirm the document has a focused reading layout and the runbook exposes appropriate execution controls.
4. Find both through Knowledge search. Verify type indicators and authorization boundaries.
5. Edit drafts and an associated workflow; verify the released read/search content stays unchanged.
6. Execute the released runbook, republish it, and reopen the earlier execution. Its document/workflow revision set must remain unchanged.
7. Attempt workflow-block insertion and execution for an ordinary document through server boundaries; both must be rejected.
8. Exercise the existing delete action and dependent-record cleanup without introducing archival or newly broken foreign-key behavior.

Update phase status and actual validation in [README.md](README.md). Record implementation lessons and concrete follow-ups in a neighboring retro.md when findings exist. Do not mark completion while required validation remains unresolved without clearly recording the limitation.
