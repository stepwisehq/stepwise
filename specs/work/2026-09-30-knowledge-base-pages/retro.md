# Knowledge base pages and publications retrospective

Completed: 2026-10-01

## What worked

- Generalizing the existing Runbook feature in place kept the change focused. The existing feature directories and browser route shape remain, while the model, API, store, and visible terminology now use Page and Knowledge concepts.
- Keeping Doc as the content primitive made exact publication reads a reference-selection concern rather than an editor rewrite.
- One immutable PagePublication reference simplified released reading, execution, and historical execution behavior. The browser journey verified that a later publication does not change an earlier execution.
- Regenerating one initial migration fit the fresh-database target and removed migration/backfill work that the product does not need.

## Implementation lessons

- Exact snapshot version 0 cannot share the old `0 means latest` convention. Latest draft references now omit the version, while publication and execution references always carry an exact version through HTTP, SignalR, cache keys, and editor recreation.
- PostgreSQL cannot apply `FOR UPDATE` to the nullable side of an outer join. Publication locks the stable Page owner row first and loads its Doc and optional Workflow separately.
- Concurrent workflow revision allocation needs a stable Workflow owner row. Both editing and publication now use the same allocation path and lock that owner before reading the latest revision.
- The current-publication pointer and publication-to-page relationship form a database cycle. The initial migration creates the tables first and adds the current-publication foreign key afterward; hard delete removes runbook execution links, clears the pointer, and then deletes the Page while retaining reusable Doc, Workflow, and Run records.
- Search result selection needs to close its outer dialog explicitly. Making the dialog controlled fixed both keyboard/mouse navigation and the browser acceptance flow.
- A draft Doc reference and an exact version-zero reference must remain distinct in client state; storing the active reference directly avoids cache-key aliasing.
- Direct execution routes need the active Page established before execution navigation derives the workspace URL; a full browser reload exposed this ordering dependency.
- Workflow-block validation belongs in the document commit path as well as the UI. Returning its expected rejection as a SignalR hub error keeps documents protected without swallowing unrelated failures.
- The old compiled EF model was not wired into the application and had become stale. Excluding it from compilation and reverting mechanical edits kept this change on the active runtime model and regenerated migration only.

- A published Page need not be executable. Ordinary documents have no workflow; an empty runbook retains its capability and publishes an empty revision. Validate execution readiness separately from publication.
- A UI-created page needs its own route immediately so publishing and reloading refer to that page.

## Follow-ups

- **Draft workflow isolation (open P1 review):** the working workflow reference uses revision 0, which resolves to the highest cached published revision. Step settings and document synchronization can mutate that cached publication. Reproduce by publishing a runbook, changing a draft step name, switching to Workflow, and exiting without publishing; the released diagram can retain the draft name. Resolve ownership of the mutable working workflow without changing editor lifetime, and add focused regression coverage for published reads and saved drafts.
- **Editor initialization race:** a Write-mode editor can accept typing before SignalR's Init message arrives and replaces the document content. This was discovered during the create/edit/publish browser journey and predates the empty-page publishing change. Address readiness separately while preserving the intended editor instance/lifecycle. The attempted readiness and lifecycle refactor was backed out at the user's request. The post-rollback browser run passed 7 of 8 tests: empty publishing succeeded for both page types, but the document edit/publish journey failed when its edited publication still had document version 0. Keep the create/edit/publish assertions to expose this issue.

- Add publication history/restore UI only when product requirements call for it.
- Add document/runbook conversion only with explicit rules for creating or retiring workflow associations.
- Consider type filters in Knowledge search if result volume makes the unified list difficult to scan.

## Integration follow-up — 2026-10-02

- PR #90 targeted the specification branch, so merging it did not merge the feature into main. Update the parent PR's title and description when it becomes the implementation PR, and verify the destination branch at final merge.
- A clean textual merge can still leave newly added tests on renamed APIs. Search for retired model and route names, and validate optional service registration as well as the semantic-enabled path.
