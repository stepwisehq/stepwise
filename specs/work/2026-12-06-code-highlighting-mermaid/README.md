# Code highlighting and Mermaid MVP

Started: 2026-12-06
Status: Complete — implementation, focused validation and independent reviews passed.
Baseline: `a49eef0d94e88481784483d2b4f6ea792d508fd4`.

## Intent

Add live syntax highlighting and Mermaid previews to existing document code blocks. The supplied draft is input, not agreed scope. Prefer a small editor enhancement with no server/schema migration or replacement editing engine.

## Repository findings

- [UI dependencies](../../../StepWise.UI/package.json) already pin Tiptap **3.35.1**, with ProseMirror model 1.25.13, state 1.4.4, transform 1.12.8 and view 1.44.1. The earlier Tiptap upgrade is complete; no editor migration belongs here.
- [Base](../../../StepWise.UI/src/editor/extensions/Base.ts) extends the standard code block with `text*` and `top block`. Preserve those semantics and upstream commands, keyboard shortcuts, input/paste rules, and HTML serialization.
- [Shared extension composition](../../../StepWise.UI/src/editor/extensions/documentExtensions.ts) supplies the [schema parity test](../../../StepWise.UI/src/editor/extensions/documentExtensions.spec.ts). Rendering/plugin additions should leave the checked-in server schema unchanged.
- [Markdown parser](../../../StepWise.Server/src/Documents/MarkdownDocumentParser.cs) and [serializer](../../../StepWise.Server/src/Documents/MarkdownDocumentSerializer.cs) already preserve the language and code text using fenced blocks. Parser tests explicitly cover Mermaid. Existing newline normalization remains the contract.
- The editor is React/Tiptap, despite the repository's general Blazor guidance. Follow existing React node-view and component conventions. [ThemeStore](../../../StepWise.UI/src/stores/Theme.ts) exposes the effective theme and applies the root `dark` class.

## Accepted MVP

1. Preserve `codeBlock`, `attrs.language`, and normal text content. No persisted tokens, SVG, or preview mode. Keep the existing code-block toolbar action.
2. Add a small language selector to code blocks in Write mode. Proposed initial set: plain text, C#, JavaScript, TypeScript, JSON, HTML, CSS, SQL, Bash, Python, YAML, Markdown and Mermaid. Existing unknown language values remain visible and editable; never silently rewrite them.
3. Highlight source live through ProseMirror decorations, including Mermaid source. Use selected language only; plain/unknown languages receive no highlighting. Resolve supported aliases for rendering without mutating imported attributes.
4. Mermaid gets local Code / Preview tabs. Default to Code while writing, Preview in read-only views. Preview renders on demand, updates for remote source changes while visible, and refreshes on theme changes. Keep the original content DOM mounted and ProseMirror-owned; hide it in Preview rather than replacing it with SVG. Moving into source editing must reveal Code so keyboard navigation cannot leave an invisible caret.
5. Show an inline, text-only render error with an obvious return to Code. Failed preview must never affect source. Read-only users can inspect Code, but cannot edit source or language.
6. Match current light/dark appearance using two bundled Shiki themes and existing theme state. No theme picker or custom theme designer.

User accepted the recommended tabs and curated-language scope and authorized implementation. Additional requested deliverables: a useful Mermaid diagram in startup-imported documentation, Editor Storybook coverage following existing conventions, and opening both the app and Storybook after validation and reviews. Leave the isolated stack running for that handoff.

## Libraries and compatibility

Registry/source inspection on 2026-12-06 suggests these exact candidates:

- **prosemirror-highlight 0.16.0**: peers accept the installed ProseMirror versions and Shiki types v4. Defaults recognize `codeBlock` and `attrs.language`. Its implementation already caches decorations for unchanged nodes, maps them through transactions, and re-evaluates the current document after asynchronous parser initialization/language loads. Do not duplicate this cache or asynchronous token-position machinery.
- **Shiki 4.6.0**: Node >=20; compatible with the root project's declared Node range. Use one shared highlighter, lazily initialized, and a curated grammar import map (or bundled language registry if all languages are selected). Use its supported aliases rather than an extensive custom alias table. Unknown/empty values must bypass the Shiki parser, which otherwise can throw.
- **Mermaid 12.4.1**: Node >=22.12; compatible with the root project's declared Node range. Lazy-import only when a preview is requested. Use the official render API, `startOnLoad: false`, `securityLevel: 'strict'`, and distinct render IDs. Verify syntax/configuration and browser bundling with this exact version during implementation.

These are metadata/source compatibility findings, not an installed build result. The first implementation gate is dependency resolution and a minimal real-editor render. Check shared ProseMirror resolution, optional peer handling, production build/chunks and the Shiki engine asset path. Stop to reassess a genuine incompatibility rather than adding a broad migration.

### Shiki versus the simpler alternative

Tiptap's CodeBlockLowlight would eliminate the thin highlighting-plugin adapter and use CSS token themes. It is a credible smaller choice if basic highlighting is sufficient; it would still require the language controls and Mermaid node view/render lifecycle. Recommend Shiki here for the requested grammar/theme ecosystem and Mermaid source highlighting, not presumed speed. Its additional costs are async highlighter/grammar initialization and engine/bundle integration. Keep that setup feature-local, and reconsider Lowlight if the first build/render gate exposes disproportionate complexity. No side-by-side performance comparison is required to choose the MVP.

## Deliberate cuts

- **No StepWise highlighting cache, SVG cache, cache invalidation layer, or persisted derived data.** Reuse library behavior and the current displayed preview only.
- **No typing debounce initially.** Source and preview are separate modes, so ordinary typing does not render Mermaid. For visible previews receiving remote edits, keep a small latest-result guard; add coalescing only if the actual smoke scenario demonstrates a problem.
- No separate Mermaid insertion action: insert code, choose Mermaid. No new node type.
- No automatic language detection, line numbers, copy/download controls, diagram zoom/pan, editor replacement, execution, autocomplete, or arbitrary theme selection. Under the recommended tabs option, also exclude split view; that choice remains pending.
- No workers, viewport virtualization, custom incremental tokenization, benchmark suite, or performance telemetry. A bounded manual responsiveness check is sufficient for the MVP; measurable issues can motivate narrowly scoped changes.
- No server-rendered diagrams or highlighted HTML exports. Markdown/HTML continue to carry source and language; diagrams are editor UI.

Keep inexpensive correctness requirements: a shared highlighter/import promise, safe Mermaid settings, noneditable controls/preview, source preservation, and ignoring obsolete results after edits/theme changes/unmount. They are not speculative performance features.

## Smallest implementation sequence

### 1. Code block and highlighting

- Add a feature-local code-block extension, React node-view component, stylesheet and highlighting setup under `StepWise.UI/src/editor/nodes/code-block/`, following neighboring node views. Keep the extension as a thin standard-CodeBlock extension; register it in Base instead of registering a second codeBlock node.
- Add the language selector using existing UI primitives. Preserve a stable content DOM and `pre`/`code` semantics. Controls are outside editable source.
- Attach prosemirror-highlight with a lazy Shiki parser; load both theme token styles so CSS theme changes do not require cache invalidation or document transactions.
- Pin dependencies with pnpm. Confirm schema parity, build and a small editing smoke before proceeding.

### 2. Mermaid preview

- Add the mode controls and render effect to the same feature. Derive rendering from source, effective theme and visible mode, not editor selection transactions.
- Handle loading/error/success locally; ignore obsolete results and clear outdated preview/error when inputs change. Use Mermaid's public queued rendering API; validate theme/config interaction with multiple blocks rather than building a scheduler by default.
- Ensure strict rendering cannot be loosened by source directives; do not enable HTML/click callbacks as a feature. Keep any SVG insertion confined to the noneditable preview.
- Preserve focus/selection when entering/leaving preview; confirm arrow-key traversal, selection, deletion and read-only modes in the real editor.

### 3. Focused validation and independent review

- Run UI tests, TypeScript/production build and existing schema parity (no schema regeneration expected).
- Exercise live highlighting, language change, plain/unknown/aliased languages, both themes, paste, undo/redo and switching documents.
- Exercise valid/invalid Mermaid and recovery, rapid mode/theme changes, remote edits while Preview is visible, multiple previews and removing a block during a pending render.
- Reuse existing real-server two-client editor coverage to verify source and language converge and survive save/reload; local preview switches must create no document steps. Check Read/Write/Execute modes where applicable.
- Run existing Documents Markdown tests; add only a narrow Mermaid export/roundtrip case if existing coverage does not protect its language/source behavior. Preserve existing newline normalization rather than asserting byte identity beyond that contract.
- Retain a small number of application-outcome tests for node-view/source preservation and stale Mermaid output where practical. Do not unit-test library caches, token colors, generic serializer behavior or registration structure.
- Manual responsiveness check: a representative document with ~50 short code blocks plus a ~500-line block, editing a short block and the long block separately. Record hardware/browser and observed typing/render latency, including cold versus warm language loading. This is a smoke check, not a performance claim or a promise to handle arbitrarily large snippets.
- Two fresh GPT-6.1 Sol read-only reviewers assess correctness and simplicity before implementation handoff.

## Planning validation and sources

Read-only repository tracing and published npm metadata/source inspection performed; no dependencies installed, app started, or tests run for this proposal. No production code changed.

- [prosemirror-highlight 0.16.0 metadata](https://registry.npmjs.org/prosemirror-highlight/0.16.0) and [published source tarball](https://registry.npmjs.org/prosemirror-highlight/-/prosemirror-highlight-0.16.0.tgz), notably `dist/index.js`, `dist/shiki.js`, and README.
- [Shiki 4.6.0 metadata](https://registry.npmjs.org/shiki/4.6.0).
- [Mermaid 12.4.1 metadata](https://registry.npmjs.org/mermaid/12.4.1).

Independent planning review: two fresh read-only GPT-6.1 Sol reviewers assessed correctness and scope/simplicity. No actionable correctness findings or blocking scope findings. The simplicity review requested distinguishing the proposed split-view exclusion from an accepted decision; corrected above. Both reviews preserve the dependency/build/runtime validation gate. Coordinator whitespace check passed; no runtime validation was claimed.

## Implementation and validation results

- Added [code-block feature](../../../StepWise.UI/src/editor/nodes/code-block/Extension.ts) with a React node view, curated language selection, lazy Shiki grammars and CSS-switched token themes. Uses Shiki's JavaScript regex engine; no WASM setup. A small alias table avoids emitting every bundled grammar. Unknown language names remain plain text, including prototype-like names such as `constructor`.
- Mermaid loads on demand and renders into disposable hidden staging DOM outside the editor. Source stays ProseMirror-owned. Preview state is local and stale source/theme results are ignored. The render helper initializes the effective app theme with strict settings before invoking Mermaid's queued public API; source cannot override theme/security settings.
- Added a useful conversion-flow diagram to the startup-imported [Documents guide](../../../StepWise.Server/src/Documents/README.md). Confirmed it appears and renders in the actual app's read view. Existing documentation workspaces are not refreshed automatically; the isolated startup provisioned it into a fresh database.
- Added Code Highlighting, Mermaid (flowchart and sequence), and Invalid Mermaid stories to the existing [Editor stories](../../../StepWise.UI/src/widgets/Editor/Editor.stories.tsx). Storybook's theme choice now updates the story RootStore theme, which takes precedence over ThemeCtx.
- Frozen-lockfile setup passed. Final UI suite: **119 passed, 1 existing skip**. Schema parity passed with no server schema changes. Existing Documents suite: **153 passed**. Production UI and Storybook builds passed; existing large-chunk and source-map warnings remain.
- Real-server Chromium suite: **3 passed**, covering the new [Mermaid collaboration/paste/publication test](../../../StepWise.Playwright/tests/code-block.spec.ts) and both existing editor integration tests. Playwright typecheck and focused lint passed.
- Browser smoke verified all 12 curated grammars, aliases, plain/unknown fallback, prototype-named unknown language followed by supported blocks, language switching and undo, real multiline keyboard editing and clipboard paste, two Mermaid previews, light/dark node and arrow colors, and imported read-only documentation. No page errors in those probes. Temporary investigation scripts were not added to the suite.
- Responsiveness smoke: 50 short TypeScript blocks plus one 500-line block, 20 synchronous insertion transactions in each target. Short-block median/max: **1.4/7.0 ms**; long-block median/max: **29.2/35.4 ms**. Chromium 153 headless on Linux, Ryzen 9 9950X host exposing 16 logical CPUs. These are warm-grammar transaction measurements, not input-to-paint latency, cold-load benchmarks, or cross-device guarantees. No custom cache or worker added.
- Startup initially failed in Aspire's coordinated .NET build without a useful compiler error. Stopping that validation stack, running a successful single-node server build and restarting resolved it; no application workaround was introduced. Semantic search was disabled for this editor-focused stack. Browser tests explicitly opted into ignoring the local development certificate's trust errors.
- Two fresh GPT-6.1 Sol reviewers checked correctness and scope/simplicity. The correctness finding about inherited alias object properties was fixed and re-reviewed. The theme-helper and test/story refinements received targeted follow-up review. **No outstanding findings.**

### Validation limits

Focused Chromium validation, not a full cross-browser or application-wide suite. No claim of arbitrary snippet-size performance. Rapid unmount/theme-race permutations were reviewed in source rather than exhaustively automated. Exports remain source fences/HTML code blocks, not rendered diagrams.

### Running handoff

The isolated stack remains running at the user's request. The app uses `https://localhost:45661`; the imported Documents guide is `/1/2/01a24e8c-8fad-7686-9548-cd9c9739411e`. Storybook uses `http://localhost:45915/?path=/story/widgets-editor--mermaid`. These allocated addresses apply only to this running stack.

Storybook opened successfully in the integrated browser with the first diagram in Preview. Opening the app there was blocked by `ERR_CERT_AUTHORITY_INVALID` for the local HTTPS development certificate; no browser-wide trust setting was changed. The app remains healthy and its read-view diagram was verified in the explicitly configured test browser.

### Follow-up: richer Mermaid examples

Added a simplified server-authenticated TLS 1.3 handshake (excluding 0-RTT/client authentication) and a canary deployment with build/staging/production subgraphs, health gates and rollback. TLS ordering was checked against [RFC 8446 section 2](https://www.rfc-editor.org/rfc/rfc8446#section-2). Both new examples rendered in Chromium in light and dark themes with no page errors; TypeScript and whitespace checks passed. Two independent GPT-6.1 Sol reviews found no scope or correctness issues. Browser validation caught a semicolon being interpreted as a Mermaid statement separator; replaced it with prose. No production behavior changed.
