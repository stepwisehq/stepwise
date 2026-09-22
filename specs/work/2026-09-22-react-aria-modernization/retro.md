# Research notes

- The app already uses React Aria Components extensively. Future work should distinguish missing components from incorrect wrapper composition and accumulated styling rules.
- Research current capabilities before preserving custom composition: multi-select ComboBox and Tree now cover substantial existing application code.
- Check published dependency metadata as well as examples. Tailwind 3/4 and merger/plugin versions are separate compatibility decisions from React Aria or React 18/19.
- Tailwind Variants slots, React Aria slots, and Spectrum SlotProvider have different responsibilities; replacing one does not automatically replace the others.
- Follow-up on typed providers: RAC already had typed contexts/Provider in the pinned 1.0.1. The opportunity is to adopt that public composition model in place of Spectrum's untyped SlotProvider, with current subpath exports and APIs. Slot values are typed, but parent/child slot names are not automatically checked against each other.
- The UI README still describes Vue. Refresh it when implementation establishes the React Aria/styling conventions.
- The user's confirmed choices and final seven-phase handoff are saved in [the execution plan](./plan.md). [The research report](./README.md) retains the evidence and tracks phase status. No implementation was performed during research or planning.

# Implementation lessons

- Tailwind 4's Vite integration processes independently imported stylesheets separately. Each stylesheet using `@apply` needed an explicit `@reference` to the global theme, and important utilities use the trailing `!` syntax.
- Upgrading RAC exposed useful type failures: nullable selection callbacks, ListBoxItem children inside GridList, render-prop class handling, and the legacy input hook's outdated generic contract. Removing dead wrappers was clearer than preserving them with casts.
- RAC multi-select ComboBox uses `value`/`onChange`, while the deprecated `selectedKey` API remains single-select. Merging selected domain objects ahead of async results keeps labels stable even when a result page omits them.
- Tree drag types deliberately expose membership checks rather than enumerating private drag data. Track the active internal drag key from `onDragStart`, then apply the same pure constraint function in pointer/keyboard operation negotiation and final drop handlers.
- RAC distinguishes same-parent `onReorder` from hierarchy-changing `onMove`. Use `onMove` as the single internal-tree mutation path when before/after targets can change parents; retaining both handlers can dispatch the same drop twice.
- The old recursive GridList made an on-item outline enclose its descendants as a side effect of DOM nesting. RAC Tree flattens visible rows, so preserve that meaning with RAC's own drop target and collection state rather than mirroring it in application state; `--tree-item-level` supplies the corresponding insertion depth.
- Keep insertion feedback out of document flow. A zero-height RAC DropIndicator can anchor an absolutely positioned pseudo-element, preserving both its accessible target and depth-specific line without moving surrounding rows.
- A useful hierarchy fixture needs contrasting shapes, not just more nodes: maximum-depth branches, a legal movable subtree, root and child leaves, adjacent siblings, and descendants make depth, reparent, no-op, and cycle behavior reviewable in one story.
- Keep deterministic populated fixtures near stories. A future work effort should establish thorough development data seeding; this migration does not depend on or recreate the former developer database.
- Disable collaboration explicitly for static editor stories instead of allowing delayed SignalR failures, and stub only feature transports needed by a story so the real MobX mutation path remains exercised.
- Storybook's global `argTypesRegex` action injection forwarded React 19 transition handlers into React 18 DOM nodes. Explicit `fn()` spies on interaction stories avoid both those warnings and accidental callback props.
- `outline-hidden` already supplies a forced-colors outline. Combining it with `forced-colors:outline` reuses the `none` outline-style variable and removes the visible focus indicator.
- The authenticated application smoke test exposed an unrelated server blocker: `StepWise.Prose.ProseMirror` cannot find its source payload. Keep that runtime/source configuration and development seeding as separate backend work rather than hiding it in UI fixtures.
