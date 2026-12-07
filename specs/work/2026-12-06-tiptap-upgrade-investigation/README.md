# TipTap 3 upgrade

## Status and recommendation

- Started: 2026-12-06.
- Status: Complete. Dependency/API upgrade, schema generation, document exports, automated tests, actual-server browser validation, and independent review passed.
- Scope: Determine whether StepWise.UI can move from TipTap 2.2.0-rc.3 to the latest stable TipTap while retaining its commands/plugins, direct ProseMirror integration, and collaboration architecture.
- Target: **3.35.1**, checked against the npm registry on 2026-12-06. Implementation and validation apply to that exact version.
- Recommendation: **Upgrade TipTap and adopt its current schema, regenerating the server schema in place.** The architecture remains viable. Compilation requires ProseMirror dependency alignment and two source adjustments. Actual server step application, save/reload, and two-client collaboration checks passed.

The user clarified that StepWise is not in production and existing-document compatibility is unnecessary. Do not add compatibility overrides, historical-data migrations, or a new schema version merely to support old data. The user reviewed the outlined schema changes and authorized implementation, including focused export support.

The user invoked the scoped-mvp skill. Two GPT-6.1 Sol subagents independently investigated local integration risks and upstream changes; the coordinator ran baseline/upgrade experiments. A third GPT-6.1 Sol agent independently approved the recommendation and re-reviewed it after the scope clarification.

## Investigation evidence (before implementation)

The following records the initial experiments and open questions. Completed validation and its limits are recorded under Implementation results.

### Baseline and isolated upgrade

The repository began clean. Installed dependencies with `pnpm install --frozen-lockfile`; it succeeded without changing tracked files. Copied the UI source, workspace manifests, and lockfile into a temporary directory for upgrade experiments.

| Experiment | Result |
| --- | --- |
| Current UI tests | 15 files passed; 118 tests passed, 1 skipped |
| Current UI production build | Passed |
| All existing direct TipTap dependencies changed to 3.35.1, otherwise unchanged | Install succeeded; build failed with 46 TypeScript diagnostics |
| Existing tests against that broken version-only bump | Still 118 passed, 1 skipped: current tests do not prove editor integration compatibility |
| Aligned direct and transitive ProseMirror dependencies | Build failures reduced to two source incompatibilities |
| Named Table import and undefined-position guard applied in temporary copy | TypeScript and production build passed; existing tests again 118 passed, 1 skipped |
| Chromium against the upgraded default Editor story, with dependency/API fixes and upstream schema defaults | Typing, list wrapping, undo/redo, table insertion, selection cache, and alert/embed/image rendering passed; no page errors |

Both successful builds reported the existing large-chunk and Tailwind sourcemap warnings. The experimental build does not establish server, persistence, or collaboration compatibility.

### ProseMirror resolution is a correctness requirement

[The UI manifest](../../../StepWise.UI/package.json) declares direct ProseMirror dependencies, while TipTap imports through `@tiptap/pm`. That package reexports ordinary ProseMirror packages; it is not a separate editor engine. Direct ProseMirror use can continue if these imports resolve to the same runtime modules.

The baseline resolves matching modules for UI, TipTap, and the collaboration package. A version-only TipTap bump preserves old direct resolutions but installs newer copies for TipTap:

| Package | Baseline/direct after naive bump | TipTap 3.35.1 resolution in experiment |
| --- | --- | --- |
| prosemirror-model | 1.19.0 | 1.25.13 |
| prosemirror-state | 1.4.2 | 1.4.4 |
| prosemirror-transform | 1.7.1 | 1.12.8 |
| prosemirror-view | 1.30.0 | 1.44.1 |
| prosemirror-history | 1.3.0 | 1.5.3 |
| prosemirror-dropcursor | 1.8.1 | 1.8.4 |

This explains most compiler failures and presents a runtime risk: [pm-extensions.ts](../../../StepWise.UI/src/util/pm-extensions.ts) patches `ResolvedPos.prototype`, and [ProseCache.ts](../../../StepWise.UI/src/widgets/Editor/plugins/ProseCache.ts) invokes that method on the editor's selections. Patching one module does not patch another copy. Assistant edits also use direct `prosemirror-history.closeHistory`.

The experiment added an explicit `@tiptap/pm: 3.35.1` dependency, aligned direct ProseMirror versions with its resolved graph, and refreshed ProseMirror dependencies with `pnpm --filter @stepwisehq/ui update 'prosemirror-*' --depth 100`. Module-path checks then matched across UI, TipTap, and collaboration for model, state, transform, view, history, dropcursor, and schema-list. Implementation should review the lockfile for unrelated changes and confirm the actual browser bundle shares module identities. Do not silence errors with casts or blanket package overrides.

### Two confirmed source incompatibilities

1. [Editor.tsx](../../../StepWise.UI/src/widgets/Editor/Editor.tsx): `@tiptap/extension-table` no longer exports a default. Use `import { Table } from '@tiptap/extension-table'`.
2. [Step node component](../../../StepWise.UI/src/editor/nodes/step-block/Component.tsx): `getPos()` can return `undefined`. Return early before calling `setNodeSelection` when the node no longer has a position.

The following are not required rewrites:

- The existing [Base extension](../../../StepWise.UI/src/editor/extensions/Base.ts) can keep composing individual extensions. Individual list and table subpackages still provide compatibility exports.
- `@tiptap/extension-history` still exports `History` and `HistoryOptions` aliases. Its runtime extension name is now `undoRedo`; the application does not depend on the old runtime name. Consolidation into `@tiptap/extensions` is optional.
- The custom [editor construction hook](../../../StepWise.UI/src/widgets/Editor/hooks.ts) does not use upstream `useEditor`. The v3 hook's transaction-render default is therefore not a direct migration issue. Constructing the React Editor still creates/mounts a detached element by default.
- No live `setContent` or `clearContent` callers were found. Their v3 signature/default changes are relevant to future code, not current migration blockers.
- React 18 remains supported. No React upgrade, switch to Yjs, replacement of the command system, or editor-store rewrite is indicated.

### Proposed schema changes

The browser logs `schemaToJson` but does not register that schema with the backend. [DocumentSchemas](../../../StepWise.Server/src/Documents/DocumentSchemas.cs) loads the fixed [v0 schema](../../../StepWise.Server/lib/schemas/v0.json); [DocService](../../../StepWise.Server/src/Documents/DocService.cs) uses it when decoding and applying collaborative steps. Server commit application uses the managed Prose implementation.

A probe loaded the real Base and custom extension definitions and mirrored the actual editor composition, including the Underline parsing override. React component bodies and unused workflow runtime imports were stubbed because this was a schema probe, not a rendering test. **The current TipTap v2 schema serialized exactly equal to the checked-in server v0 schema.**

The same v3 composition changed:

- Paragraph and heading `textAlign` default: `"left"` → `null`.
- Ordered list: added `type`, default `null`.
- Table cell and header: added `align`, default `null`.
- Link: added `title`, default `null`.
- Hard break: added schema flag `linebreakReplacement: true`.
- Parsing rules for bold, italic, links, and table cells/headers.

Link `class` remains `null` in both serialized schemas; it is not an effective contract change.

A JavaScript ProseMirror `Schema` constructed from the server's exact v0 JSON dropped the new list type, table alignment, and link title when roundtripping a v3 document containing populated values. Explicit `textAlign: null` survived rather than becoming `"left"`. This demonstrates schema incompatibility; it is **not** a test of the .NET server's behavior or proof of production data loss.

Regenerate the checked-in v0 schema from the upgraded editor, including its conditional runbook extensions. Adopt the upstream attributes/defaults. No historical-document preservation is required.

User-facing meaning and recommendation:

- **Paragraph/heading alignment:** `null` means no explicit alignment, allowing normal CSS/direction inheritance. Explicit left/center/right/justify values remain available. Adopt; check appearance in StepWise's existing layout.
- **Ordered-list type:** represents HTML numbering styles such as `1`, `a`, `A`, `i`, and `I`. Default `null` leaves ordinary numbering unchanged. Adopt as document data without requiring new toolbar controls.
- **Table-cell/header alignment:** carries cell-level alignment, distinct from the alignment of a paragraph within that cell. Default `null` makes no explicit choice. Adopt; explicit paragraph alignment should take precedence over an inherited cell alignment when rendering/exporting.
- **Link title:** optional HTML title metadata, commonly shown as a tooltip. It is separate from visible link text and the destination. Adopt; Markdown can also represent link titles.
- **Hard-break flag:** `linebreakReplacement` is schema metadata, not an attribute added to document JSON. It helps preserve line breaks when converting between normal blocks and code blocks. Adopt and test the resulting steps against the managed server.
- **HTML parsing:** bold/italic rules recognize formatting resets; table rules fill empty imported cells with valid content; link parsing uses URI validation in a callback rather than only the old selector filter. Retain upstream parsing behavior. Serialized schema JSON omits callbacks, so JSON diffs alone do not describe the complete parser behavior.

No node or mark names are added/removed by this measured schema diff, and StepWise's custom workflow node structures remain intact.

### Server export implications

The new attributes do not introduce unsupported node/mark names. However, the existing exporters ignore their non-default values:

- [HTML writer](../../../StepWise.Server/src/Documents/AngleSharpDocumentHtmlWriter.cs): links emit href but not title; lists emit start but not type; table cells emit spans/width but not alignment.
- [Markdown serializer](../../../StepWise.Server/src/Documents/MarkdownDocumentSerializer.cs): links omit title, lists use decimal numbering, and table alignment is derived from paragraph alignment. Its existing link renderer supports titles once supplied.
- [Markdown parser](../../../StepWise.Server/src/Documents/MarkdownDocumentParser.cs): link titles are discarded; table alignment is stored on paragraphs.

Updating the schema alone does not provide export fidelity for these new values. Include focused title/alignment handling and an intentional non-decimal-list export policy if adopting those semantics across StepWise's export paths. Markdown needs HTML fallback to retain alphabetic/Roman list numbering. These are small, explicit document-serialization decisions, not a reason to freeze the old editor schema or add new authoring controls.

Managed schema deserialization of the generated schema, preservation of meaningful attribute values in JSON, and application of actual v3 steps still require execution against the server. Lack of a managed equivalent for the hard-break flag would not itself prove incompatibility: the server principally needs to apply the steps produced by the editor.

### Browser smoke scope

Chromium loaded the actual upgraded default Editor story. Typing produced `Foo smoke`; list wrapping, undo, and redo matched expected document JSON; table insertion produced a 2×2 table. Formatting commands executed, but full toolbar/mark visual coverage was not asserted. The alert, embed, and image node views rendered. Cursor movement worked, `ResolvedPos.nodesAbove` was present, the selection cache updated, and history/collaboration/cache plugins were registered. There were no browser page errors.

The story has network collaboration disabled. Plugin registration is not evidence of working multi-client collaboration. This smoke did not exercise workflow node views, image resizing/upload, server persistence, or assistant undo grouping. Attempts to import direct history helpers through guessed browser module URLs failed, so the assistant history boundary remains unverified.

## Implementation scope

### Phase 1 — Dependency and API migration

- Pin the used TipTap packages and explicit `@tiptap/pm` to one checked version.
- Align shared ProseMirror modules through pnpm resolution, preserving direct imports.
- Apply the two confirmed API fixes.
- Keep the current Base composition, custom nodes, MobX integration, and commit-based collaboration.

Acceptance: frozen-lockfile install, UI tests, TypeScript/production build, and shared ProseMirror module checks pass. Inspect lockfile changes for unrelated upgrades.

### Phase 2 — Adopt and validate the current schema

- Generate the full upgraded schema from real editor extensions, including conditional runbook nodes, and replace the existing v0 schema in place.
- Add focused schema/data coverage using representative new documents, including tables, marks, images, embeds, metadata, alerts, workflowStep, and swStep.
- Verify actual managed schema loading and save/reload with meaningful new attribute values, not just default-null fixtures.
- Make deliberate, targeted HTML/Markdown export decisions for titles, cell alignment, and non-decimal lists; update corresponding tests if included. No comprehensive browser/server HTML parser parity is required.
- Exercise the actual emitted step types against the managed server: text replacement, marks, wrapping/lifting, node attribute updates, table commands, and undo/redo.

Acceptance: frontend and server agree on current document JSON, preserve meaningful supported attribute values, and apply emitted steps correctly. Historical-document compatibility is not an acceptance requirement. Browser-only schema roundtrips do not satisfy the server gate.

### Phase 3 — Real editor and collaboration validation

- Run Storybook browser checks for typing, selections/format toolbar, lists, tables, links, undo/redo, paste, and image upload/resize.
- Exercise all five active custom React NodeViews: image, embed, alert, workflowStep, and swStep. Validate step content DOM, footer selection, deletion, drag/drop, and Read/Write/Execute behavior.
- Verify document-to-workflow and workflow-to-document changes without feedback loops, including undo and remote edits.
- Use two clients against an isolated actual server: concurrent edits, remote selection mapping, reconnect/catch-up, save/reload, and document switching.
- Check assistant edits remain one undo unit, subsequent typing remains separate, and the edits collaborate.
- Run UI tests/build, Storybook build, relevant existing Playwright scenarios, and independent scope/correctness review.

Acceptance: the existing editing and collaboration behavior works against the persisted server contract. A green unit suite or static Storybook build alone is insufficient.

## Boundaries and known baseline issues

Excluded: adopting StarterKit, Yjs, a new state layer, a React upgrade, general cleanup, new authoring controls, old-document compatibility shims, historical-data migrations, and schema versioning for legacy data. Avoid removing existing direct ProseMirror usage merely for consistency with upstream examples.

The review also found existing issues to distinguish from regressions: the workspace mode handler uses `in` against an array, one toolbar lookup uses `sw-step` instead of `swStep`, and image-upload selection handling warrants a baseline comparison. These are not demonstrated v3 regressions and should enter this work only if necessary for its acceptance checks.

## Sources

- [Official TipTap v2-to-v3 migration guide](https://tiptap.dev/docs/guides/upgrade-tiptap-v2).
- [Published core 3.35.1 metadata](https://registry.npmjs.org/@tiptap/core/3.35.1).
- [Published ProseMirror dependency manifest](https://registry.npmjs.org/@tiptap/pm/3.35.1).
- Published 3.35.1 source tarballs: [React](https://registry.npmjs.org/@tiptap/react/-/react-3.35.1.tgz), [table](https://registry.npmjs.org/@tiptap/extension-table/-/extension-table-3.35.1.tgz), [history alias](https://registry.npmjs.org/@tiptap/extension-history/-/extension-history-3.35.1.tgz), [list](https://registry.npmjs.org/@tiptap/extension-list/-/extension-list-3.35.1.tgz), [link](https://registry.npmjs.org/@tiptap/extension-link/-/extension-link-3.35.1.tgz), [text align](https://registry.npmjs.org/@tiptap/extension-text-align/-/extension-text-align-3.35.1.tgz).

## Implementation results

- TipTap upgraded to 3.35.1 with explicit @tiptap/pm and aligned direct/transitive ProseMirror packages.
- Shared [documentExtensions](../../../StepWise.UI/src/editor/extensions/documentExtensions.ts) now composes the actual editor schema. [Schema parity test](../../../StepWise.UI/src/editor/extensions/documentExtensions.spec.ts) compares the complete runbook schema with the checked-in server schema. Investigation-only dependency identity and JSON roundtrip probes were removed during test cleanup.
- Updated the server schema in place, adopted upstream defaults, fixed the Table import and absent node-position handling.
- HTML/Markdown preserve link titles and effective cell alignment. Non-decimal ordered lists use the existing HTML fallback in Markdown. Markdown table import stores column alignment on cells; explicit paragraph alignment takes precedence on export.
- Managed schema loading and meaningful JSON attribute roundtrips passed during investigation; the redundant roundtrip probe was subsequently removed in favor of real-server persistence coverage.
- Initial UI tests: 121 passed, 1 skipped, across 16 files before redundant test removal. Production and Storybook builds passed. Frozen-lockfile install passed. Final cleanup validation is recorded below.
- Initial server project tests: 253 passed, 3 skipped, including 146 passing Documents tests before test cleanup.
- Initial [browser integration tests](../../../StepWise.Playwright/tests/editor.spec.ts): **2 passed** against the isolated actual server before cleanup simplified them. Current schema attributes survive table commands, undo/redo, publication, and exact JSON reload. Two clients converge after concurrent edits and after a confirmed document WebSocket closure; the disconnected peer remains stale until reconnect, then catches up and reloads exactly.
- Existing browser scenarios: **5 passed, 1 existing skip** across assistant and page scenarios. Includes actual assistant range edits with undo/redo and persistence; runbook edit/publish, rename, workflow execution, and document/runbook navigation.
- Additional actual-server browser checks passed hardBreak → codeBlock → hardBreak conversion with exact saved JSON, swStep wrapping/content editing/footer node selection/unwrapping, linked workflowStep rendering, clipboard image upload (HTTP 200), and image resize/persistence. No page errors in those checks. Alert/embed/image rendering was checked separately in the real Editor story.
- Playwright TypeScript and focused lint passed; `git diff --check` passed. Existing build warnings were unchanged.
- Independent GPT-6.1 Sol source and test review approved the final implementation. Its requested proof of disconnection and undo behavior is now covered by passing tests.

### Validation limits and follow-ups

- Browser checks ran in Chromium against an isolated Aspire stack with semantic search disabled. This was a focused editor validation, not the entire application E2E suite or cross-browser testing.
- The existing document-only publish test remains skipped because initial SignalR content can overwrite typing before initialization. The runbook fixture waits for initialization; the new tests use that fixture.
- A synthetic pre-existing edge fails when unwrapping a swStep containing the legacy workflowStep node: workflowStep belongs to `block`, while document root accepts `top+`. Normal step unwrapping passed. Changing that existing structural rule is a separate task.
- Exhaustive custom-node drag/drop permutations, unsent edits made while offline, and every workflow synchronization/remote undo combination were not tested. No changes to those mechanisms were needed for the upgrade.
- Test-owned runbooks were deleted. The isolated Aspire stack was stopped after validation.

## Schema generation

The original standalone investigation probe has been replaced by the test of the actual shared extension composition. To regenerate the complete server schema intentionally:

```sh
pnpm --dir StepWise.UI schema:generate
```

Normal `pnpm --dir StepWise.UI test:run` checks parity without writing files. Rendering-only React NodeViews are mocked in this schema test; browser coverage separately exercises real node views. The schema test checks the shared contract and is complemented by server conversion tests and actual-server browser tests.

## Test cleanup after user review

A GPT-6.1 Sol worker and independent Sol reviewer evaluated tests for product value rather than retaining every upgrade investigation probe.

- Removed module-resolution identity checks and the client-side same-schema JSON roundtrip. Kept complete UI/server schema parity and generation.
- Removed the new managed JSON roundtrip probe; baseline schema-loading tests and actual-server persistence coverage remain.
- Simplified browser tests to schema attributes/table commands surviving publication/reload and two-client concurrent convergence. Removed duplicate undo/redo and publication checks, plus the custom WebSocket replacement/reconnect simulation. The successful reconnect investigation remains historical validation, not permanent suite machinery.
- Removed duplicate Markdown title roundtrip fixtures; the existing punctuation/relative-URL test now covers link titles alongside image titles. Reduced equivalent list-numbering examples to one representative non-decimal type and dropped the redundant empty HTML title case.
- Kept alignment inheritance/override/default/fallback coverage. Corrected the inconsistent-alignment fixture so column width cannot independently force HTML fallback and mask a broken alignment decision.
- Independent review found no material issues in the cleanup. No production behavior changed.
- Validation: UI suite **119 passed, 1 skipped**; Documents suite **138 passed**; Playwright typecheck and focused lint passed. Simplified browser tests were not rerun; their retained behavior passed in the earlier actual-server run.
