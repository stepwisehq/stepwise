# Knowledge base pages and publications MVP

Started: 2026-09-30  
Status: Scoped — implementation not started

## Objective

Evolve StepWise from a product where every navigable content item is a runbook into a knowledge base containing documents and executable runbooks. Keep one navigation tree, one search experience, and one content editor.

This work record is the implementation handoff to Codex. This PR contains the agreed product direction and high-level decisions only; it does not implement the feature.

## Why

Reference material, explanations, and procedures belong together. A user should be able to create a "Production infrastructure" document and place "Restart the API" and "Restore a backup" runbooks beneath it without giving every item a workflow or execution UI.

The current Runbook container combines page identity and hierarchy with a required workflow. Generalizing that container lets ordinary knowledge content participate in the same experience while preserving StepWise's execution capability.

Doc is already a low-level building block: the backend for a ProseMirror document. It may also back comments and other rich-text content. Knowledge-base identity, navigation, and publication semantics must live above Doc.

## Agreed high-level decisions

### 1. Page is the navigable knowledge-base entity

Generalize the existing Runbook container into Page. Page owns its title, organization/workspace scope, hierarchy/order, content reference, and publication relationship.

Conceptual shape, not a prescribed EF mapping:

~~~text
Page
  Id
  Name
  OrgId, WorkspaceId
  ParentId, Rank
  DocId
  optional workflow association
  CurrentPublicationId?
  author and timestamps
~~~

Retain existing hierarchy infrastructure as appropriate. Both ordinary pages and runbooks can appear in the same tree and participate in mixed nesting. Do not introduce folders or collections for this MVP.

### 2. A runbook is a page with an explicitly associated workflow

Do not introduce a separate Runbook entity merely to wrap Page and Workflow. The workflow association defines the runbook capability; avoid a separately mutable Kind field that duplicates that fact. A derived type discriminator in a DTO/UI is fine.

The UI can offer "New document" and "New runbook." The latter creates a page and its workflow. Ordinary documents neither create nor load a workflow.

An ordinary hyperlink to a workflow does not make a page a runbook. The explicit association means that workflow executes the page's procedure.

Read capabilities come from the publication being read; draft editing uses the working page's associations. Never combine a published document with a newer draft workflow.

A separate runbook extension can be reconsidered if concrete responsibilities emerge, such as multiple workflows or execution-specific configuration. Those are not part of this MVP.

### 3. Doc remains a reusable content primitive

Doc continues to own ProseMirror content, changes, snapshots, and associated low-level content facilities. Referencing a Doc does not make an object a Page.

Comments and other future Doc consumers must not automatically become knowledge-base entries or search results. Page-level indexing and navigation operate on Pages.

Publishing as a page belongs to PagePublication. Review current DocSnapshot.IsPublished usage and move page-publication responsibility to the page layer without broadening this work into a redesign of all Doc consumers.

### 4. PagePublication records the immutable released state

Keep a distinct PagePublication entity. A document snapshot alone cannot capture the complete released state of a page with executable resources.

~~~text
PagePublication
  Id
  PageId
  DocId, DocVersion
  WorkflowId?, WorkflowRevision?
  PublishedAt, PublishedBy
~~~

A regular page publication pins its document snapshot. A runbook publication pins both the document snapshot and workflow revision. Page.CurrentPublicationId identifies the current release; a new draft need not change it.

Publication rules:

- Capture a consistent set of revisions and advance the current-publication pointer atomically.
- Publications are immutable; changing released content or dependencies produces a new publication.
- Retain pinned revisions while publications reference them.
- Reading or executing a publication resolves its pinned revisions, never "latest."
- Executions reference the publication they used so later edits and publications cannot change historical meaning.
- Treat the nullable workflow ID/revision as a pair and enforce valid associations and organization/workspace boundaries.

Other revisioned resources may need to be pinned in the future. PagePublication is the place to capture them. Start with explicit references and database integrity; defer a generic resource registry or polymorphic manifest until a concrete additional resource warrants it.

Pin resources required to reproduce the released page's content or procedure definition. Ordinary hyperlinks may remain live references. Revision pinning does not promise that external systems or runtime inputs remain unchanged.

## MVP user experience

- Rename the runbook navigation surface to **Knowledge**, with a single mixed page tree.
- Provide **New document** and **New runbook** choices and distinct, restrained icons.
- Support creating, renaming, moving, editing, publishing, and deleting ordinary pages using existing conventions.
- Open both types in reading mode.
- Give documents a focused layout: breadcrumb, title, content, and Edit; publishing remains available in edit mode.
- Expose Run, Workflow, and existing execution-specific views/panels only for runbooks and where the current mode supports them.
- Reuse the rich-text editor, images, attachments, links, code content, and document infrastructure.
- Do not allow ordinary documents to introduce workflow-dependent blocks or be executed; enforce this on the server as well as in the UI.
- Search both page types together using existing search infrastructure, with a type indicator. An All / Docs / Runbooks filter is optional polish, not a delivery blocker.
- Preserve existing authorization boundaries and published-content search behavior. Unpublished edits must not replace released content in search.

## Implementation areas to inspect

Paths below are starting points from the repository review; inspect the current implementation before making changes.

| Area | Starting points | Intended change |
| --- | --- | --- |
| Content and revisions | server/src/Documents/Doc.cs | Preserve the content primitive; separate page publication semantics |
| Page model and releases | server/src/Runbooks/Runbook.cs | Generalize container; optional workflow; immutable page publications |
| API contracts | server/src/Runbooks/RunbookDto.cs and Controller.cs | Page CRUD/navigation contracts; optional workflow; publication-aware execution |
| Publishing and execution | Runbooks controller/service and orchestration integration | Resolve one published revision set consistently |
| Search | server/src/Runbooks/RunbookService.cs and RunbookSearchService.cs | Index/search pages of both types without indexing arbitrary Docs |
| Workspace state | ui/src/stores/WorkspaceCtx.ts and Runbook.ts | Active page state; conditional workflow loading |
| Content shell | ui/src/screens/shell/runbookContent/ | Shared page shell with capability-specific controls |
| Navigation and search UI | ui/src/components/widgets/RunbookList/ and RunbookSearch/ | Mixed tree and unified results |

Follow AGENTS.md and specs/server-feature-conventions.md. Reuse existing feature boundaries, editor infrastructure, generated-client conventions, and migration practices. Avoid a parallel document product or duplicated CRUD/search pipelines.

## Migration and compatibility

Existing runbooks become pages with workflow associations. Preserve IDs, parent/order relationships, content, workflow associations, permissions, and execution history. Existing user-facing links must continue to resolve, using compatible routes or redirects as needed.

Inspect existing publications and executions before designing the migration. Preserve exact historical document/workflow revision pairs; do not backfill history using current/latest revisions. Where legacy records cannot establish an exact publication association, document the limitation and choose a lossless migration strategy rather than inventing historical facts.

Adapt indexing to both page types and record any required reindex/backfill behavior. Keep the rollout bounded; internal naming and route choices should serve the new model without forcing unrelated rewrites.

## Suggested implementation phases

- [ ] Inspect persistence, publication, execution, authorization, search, and UI coupling; record concrete migration choices.
- [ ] Introduce/generalize Page and PagePublication, migrate existing data, and preserve historical revision references.
- [ ] Implement page operations, consistent publication, and publication-based execution.
- [ ] Generalize workspace state, mixed navigation, creation, and the document reading/editing experience.
- [ ] Generalize search while preserving publication and authorization behavior.
- [ ] Validate the core scenarios, review scope, and record results and remaining limitations here.

Exact class names, EF mappings, route transitions, and migration sequencing remain implementation decisions. The semantic boundaries and MVP scope above are the handoff requirements.

## Acceptance and validation

Primary product scenario: create a "Production infrastructure" document, place a "Restart the API" runbook beneath it, find either through one search, and run the procedure without seeing execution controls while reading the document.

Focused behavioral coverage should establish:

- A document can be authored, published, read, and found without creating/loading a workflow.
- Mixed hierarchy, movement, and existing links work for migrated runbooks and new pages.
- Document execution and workflow-dependent content are rejected at the appropriate server boundary.
- Publishing pins the document and optional workflow together; a failed publication cannot expose a partial release.
- Later draft edits or workflow revisions do not alter a released page, search content, or an existing execution.
- Republishing changes the current release while preserving older publications and executions.
- Search finds both page types and maintains current access boundaries.
- Migration preserves existing content, hierarchy, and historical revision references.

Use focused tests for publication consistency, execution, migration, and search, plus UI/build checks and a walkthrough of the primary scenario. Do not add exhaustive tests for trivial renamed CRUD. Record actual commands and outcomes when implementation occurs.

Validation for this handoff PR: documentation reviewed against the discussion and repository work-record conventions. No application code changed; application tests were not run.

## Out of scope

- Separate Runbook entity without a concrete additional responsibility.
- Generic revisioned-resource registry or publication manifest framework.
- Multiple executable workflows per page.
- New folders/collections, tags, backlinks, templates, or per-page permissions.
- User-facing document/runbook conversion.
- New approval policies, scheduling, or default-input systems.
- Editor rewrite, workflow engine redesign, or search ranking redesign.
- Additional publication-history or rollback UI beyond what the MVP requires.

## Review and follow-up

This scope reflects the progression from a generic knowledge base to a Page with an optional workflow, with Doc preserved as infrastructure and PagePublication responsible for pinning released resources. Earlier suggestions of a stored Doc/Runbook Kind field are superseded by the workflow-derived capability decision.

Keep implementation status and validation in this README. Record lessons and suggested follow-ups in retro.md when there are actual implementation findings.
