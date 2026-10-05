# Restore Page list spacing and states

Started: 2026-10-04  
Status: Implementation complete. Unit, build, Storybook interaction, component browser, and full-application smoke checks passed. Native pointer Escape cancellation needs interactive confirmation.

## Objective

Correct Page list indentation, expansion defaults, and interaction colors after the React Aria/Tailwind modernization. Preserve the current React Aria Tree architecture and implement the fixes through its public APIs and styling hooks.

## Agreed decisions

- Restore a single 24px indentation increment per hierarchy level.
- Retain collapse controls and document/runbook icons; compact and align their layout. Following browser feedback, remove the separate six-dot drag grip and use the page-type icon as the existing RAC keyboard drag button.
- Expand loaded and newly introduced branches by default. Respect explicit manual collapses during the current session, including sidebar remounts and read/edit transitions.
- Reset expansion preferences on organization changes and browser reload. Do not persist them to storage.
- Restore the previous selected, pressed, focus, and drag/drop colors locally, including selection taking precedence over hover.
- Work with React Aria Components, existing MobX ownership, Tailwind 4, and the current component wrappers. Simplify conflicting code rather than adding corrective layers.

## Research evidence

The principal changes landed in [React Aria/Tailwind modernization #77](https://github.com/stepwisehq/stepwise/pull/77), commit `813d642` (2026-09-22). [Page refactor #90](https://github.com/stepwisehq/stepwise/pull/90), commit `30f7d83` (2026-10-01), subsequently added the document/runbook icon.

1. **Duplicate indentation:** [TreeGridList](../../../ui/src/components/TreeGridList/TreeGridList.tsx) adds 20px of per-level padding through a typed CSS `attr()` calculation, while [its stylesheet](../../../ui/src/components/TreeGridList/TreeGridList.css) adds 24px of per-level margin. An isolated browser check of the equivalent CSS confirmed cumulative offsets of 0/44/88px with a 16px root font. The former recursive list added 24px per level. Typed `attr()` support can make the current behavior browser-dependent.
2. **Leading controls:** [PageTreeRow](../../../ui/src/components/widgets/PageList/PageList.tsx) places the added chevron/spacer, existing drag handle, and later page-type icon before the title. Chevron buttons currently default to 32px minimum width, while leaf placeholders are 24px.
3. **Expansion:** the old list rendered descendants unconditionally. The replacement initializes expanded keys only once, when the page store first becomes nonempty. [WorkspaceCtx.loadActivePage](../../../ui/src/stores/WorkspaceCtx.ts) can independently load one page before the complete list. Initializing from that partial store can leave later branches collapsed. This failure path was established from source inspection, not reproduced in the full application during planning.
4. **Colors:** selected dark rows changed from zinc-600/white to zinc-900/gray-100; focus changed from slate-400 to semantic indigo; explicit pressed-row styling disappeared; insertion indicators changed from purple to semantic indigo.
5. **State ownership:** selection colors the outer tree item, but hover colors an inner full-width element. Its opaque background covers the selected fill. Previously the competing states shared one element.

No full-application browser validation or automated test execution was performed during research. The current Page list unit tests cover drop-operation constraints; its existing story preloads the hierarchy and does not expose the partial-load expansion problem.

## Framework-aligned implementation requirements

- Retain `Tree`, `TreeItem`, `TreeItemContent`, and recursive `Collection` composition. Let RAC own collection accessibility, keyboard navigation, focus, and interaction mechanics.
- Use RAC's documented `--tree-item-level` for indentation. Replace both the typed `attr()` padding and hard-coded level-two/level-three selectors with one logical indentation rule.
- Use RAC's `data-hovered`, `data-pressed`, `data-selected`, and `data-focus-visible` attributes, or their public render props, for state styling. Do not add DOM listeners or duplicate interaction booleans.
- Keep `slot="chevron"` and `slot="drag"` on the existing RAC-backed buttons. Use the existing button size API for density.
- Keep controlled `expandedKeys`/`onExpandedChange`. Derive expanded branches from current domain data and explicit collapsed preferences. `defaultExpandedKeys` expresses initial state only and does not implement our policy for later arrivals.
- Retain `useDragAndDrop`, `onMove`, and `getPageDropOperation`. RAC's drag/drop state and collection remain authoritative; custom code only renders the product-specific insertion/subtree visuals.
- Keep interaction styles together in the component stylesheet, with explicit state precedence. Remove superseded utility classes rather than competing with them using specificity or `!important`.
- Preserve forced-colors behavior and keyboard focus visibility.

References: [RAC Tree documentation](https://react-aria.adobe.com/Tree), [prior modernization work](../2026-09-22-react-aria-modernization/README.md), and [modernization lessons](../2026-09-22-react-aria-modernization/retro.md). Verify the implementation against the repository's pinned RAC 1.21.1 APIs; do not upgrade dependencies for this fix.

## Implementation phases

### Phase 1 — Row layout and state styling

Dependencies: none. Can proceed independently of phase 2, but both touch the Page list component and must be integrated carefully.

1. Update [TreeGridList.tsx](../../../ui/src/components/TreeGridList/TreeGridList.tsx) and [TreeGridList.css](../../../ui/src/components/TreeGridList/TreeGridList.css):
   - Define one local indentation value of 1.5rem and apply it once per level using `--tree-item-level` and logical margin.
   - Reuse the value for insertion indicators and `DropSubtreeBoundary` alignment. Preserve intentional insertion-line inset and out-of-flow rendering.
   - Scope insertion-indicator styles to this tree so importing its stylesheet does not restyle other collections.
   - Give one row element ownership of hover, pressed, and selected backgrounds. Remove the inner competing hover background.
   - Preserve the selected border, shadow, pink marker, and visible focus treatment without introducing selection-related layout shifts.
2. Update `PageTreeRow` in [PageList.tsx](../../../ui/src/components/widgets/PageList/PageList.tsx):
   - Use `SwButton` size `sm` for chevrons and the page-type icon drag button, giving each a 24px control column. The separate grip column was removed following browser feedback.
   - Give leaf placeholders a matching nonshrinking 24px width; prevent the page-type icon from shrinking.
   - Retain title truncation, a 40px minimum row height, hover/menu behavior, and document preloading.
   - Keep flex/intrinsic layout responsible for available title width; do not introduce DOM measurement or viewport arithmetic.
3. Apply this state palette:

| State | Appearance |
| --- | --- |
| Selected, light | White background, gray-300 border, pink-500 marker, existing selection shadow |
| Selected, dark | Zinc-600 background, white text, gray-300 border, pink-500 marker |
| Hover, unselected | Zinc-200 light / zinc-700 dark |
| Pressed, unselected | Stone-200 background |
| Keyboard focus | Slate-400 ring |
| Insertion and subtree drop targets | Purple-500 |

Background precedence: selected, then pressed, then hover, then normal. Focus and drop feedback remain independently visible. Ensure selected dark-row icons have appropriate contrast despite button-level text classes; make any necessary adjustment locally. Restore the named color tokens, not an entire obsolete Tailwind palette.

Acceptance: same-depth parent/leaf titles align; root/child/grandchild row indentation is 0/24/48px at a 16px root font; selected appearance survives hover; changing selection does not shift titles; drag boundaries match row depth without moving the layout.

### Phase 2 — Reliable default expansion

Dependencies: none; may proceed alongside phase 1.

1. Add transient collapsed-page IDs to [WorkspaceCtx](../../../ui/src/stores/WorkspaceCtx.ts), using its existing observable state/action conventions. This context outlives sidebar remounts and already owns workspace UI preferences.
2. Derive expanded IDs from current parent pages in the active organization, excluding explicitly collapsed IDs. Keep React Aria types and event adaptation in the UI; store page IDs as domain strings.
3. Connect `PageList` to the derived expansion through RAC's controlled props. Update collapsed preferences from `onExpandedChange`, preserving choices for descendants hidden under a collapsed ancestor. Remove `initializedExpansion` and its initialization effect.
4. Clear collapsed preferences in the existing organization-change reaction. Do not add local storage, request-completion flags, timers, or a second load-coordination mechanism.

Required outcomes:

- A fully preloaded hierarchy begins expanded.
- An initially empty store, or a single deep-linked page followed by the full hierarchy, produces the same expanded result.
- A leaf gaining its first child expands by default.
- Adding or moving other pages does not reopen a manually collapsed branch.
- Adding descendants beneath a collapsed ancestor leaves that ancestor collapsed.
- Collapsing/reopening an ancestor preserves a descendant's earlier manual collapse.
- Read/edit transitions and sidebar remounts preserve preferences; organization changes and browser reloads reset them.
- Navigating to a page does not introduce a new automatic ancestor-reveal policy in this change.

### Phase 3 — Regression coverage and browser validation

Dependencies: phases 1 and 2.

1. Extend [WorkspaceCtx.spec.ts](../../../ui/src/stores/WorkspaceCtx.spec.ts), reusing its real PageStore/WorkspaceCtx setup, to cover partial loading, new branches, preserved explicit collapses, and organization reset. Test observable behavior rather than implementation details.
2. Refactor [PageList.stories.tsx](../../../ui/src/components/widgets/PageList/PageList.stories.tsx) so each fixture owns a fresh store rather than sharing mutable module-level state. Retain the existing three-level hierarchy and real MobX move behavior.
3. Add deterministic fixture controls/scenarios for delayed hierarchy arrival, a newly introduced branch, and sidebar remount. Use explicit actions/deferred responses rather than arbitrary sleeps.
4. Add interaction assertions for default expansion, collapse/re-expand, hidden descendant preferences, and remount behavior. Follow the existing `play`/semantic-query pattern in [AlertDialog.stories.tsx](../../../ui/src/components/AlertDialog/AlertDialog.stories.tsx).
5. Retain the [Page list drop-operation tests](../../../ui/src/components/widgets/PageList/PageList.spec.ts); do not rewrite the move rules or add a new test framework.

## Verification checklist

Install dependencies with pnpm if needed. The UI dependencies were not installed in this worktree at initial inspection.

- [x] Run `pnpm --dir ui test:run`.
- [x] Run `pnpm --dir ui build`.
- [x] Run `pnpm --dir ui build-storybook`.
- [x] Execute the interaction stories in a browser and check their assertions. A successful Storybook build does not execute interaction tests.
- [x] Measure indentation and same-depth parent/leaf title alignment across all three levels.
- [x] Inspect normal, hovered, pressed, selected, selected-hovered, and keyboard-focused rows in light and dark themes; check the pink marker and icon contrast.
- [x] Check narrow sidebar truncation, leading-control alignment, and menu access.
- [x] Exercise arrow-key expand/collapse, row navigation/selection, and row menus.
- [x] Exercise keyboard and pointer dragging: insertion at each level, on-item subtree boundaries, cancellation, and legal cross-parent moves. Confirm no layout jump and continued rejection of cycles/over-depth moves.
- [x] Check forced-colors focus and drop feedback.
- [x] Smoke-test a deep link and a read/edit/read transition in the running application when available. Follow the repository Aspire workflow for starting/discovering an app instance; do not assume fixed ports.
- [x] Record actual results, environment limitations, and review findings here. Mark completion only when required checks are satisfied or clearly document remaining work.

## Scope boundaries

Included: Page list layout, local tree state styling, transient expansion preferences, focused tests/stories, and this work record.

Excluded: dependency upgrades, global theme redesign, generic button redesign, new persistence, Page APIs/database changes, hierarchy-depth changes, drag/drop business-rule changes, navigation redesign, and unrelated component migrations. The reusable tree story should receive a smoke check because it shares TreeGridList styling.

## Progress and review

| Phase | Status |
| --- | --- |
| Research and user alignment | Complete |
| Layout and state styling | Complete |
| Expansion behavior | Complete |
| Regression coverage and validation | Complete for unit/build/component/application checks; native pointer Escape confirmation pending |
| Final diff review and retrospective | Complete; limitations recorded below |

During implementation, review against both acceptance criteria and framework-aligned requirements. Record lessons and suggested follow-ups in [retro.md](./retro.md). Keep this work folder path stable after completion.


## Implementation results — 2026-10-04

- One tree-owned `--tree-indent: 1.5rem` now supplies logical row indentation, insertion offsets, and subtree boundary alignment through RAC's `--tree-item-level`. Removed both typed `attr()` padding and hard-coded depth selectors. Insertion selectors are scoped to `.sw-Tree` and remain out of flow.
- The tree item owns all competing backgrounds through RAC's state attributes. Selected > pressed > hover is explicit. A transparent border reserves the selected border's space. Selected shadow, gray-300 border, pink-500 marker, slate-400 focus ring, and purple-500 drop feedback are restored locally, including forced-colors rules.
- Chevron and page-type icon drag buttons use the existing `sm` size, leaf placeholders cannot shrink, and page-type icons cannot shrink. The icon replaces the separate six-dot grip, retaining the RAC `drag` slot without an extra leading column. Local button text inheritance preserves white selected-row icons in dark mode, including the menu icon. Row minimum height, title truncation, menu behavior, and document preloading remain intact.
- `WorkspaceCtx` owns observable session-only collapsed page IDs and derives expanded branches from current active-organization data. The UI adapts RAC keys to domain strings. The existing organization reaction clears preferences; no storage, load-completion tracking, or initialization effect remains.
- Five new store tests cover preloaded versus partial/deep-link loading, first-child arrivals, collapsed ancestors and descendants, mode changes, real PageStore moves, temporarily childless branches, organization filtering/reset, and fresh sessions. Existing drop-operation tests are unchanged.
- Each Page list story fixture owns a fresh RootStore and uses that store's OrgCtx consistently. Explicit fixture actions load the hierarchy, add children, change mode, and remount the sidebar. Default, DelayedHierarchy, DeepLinkedPage, and NewBranch have semantic `play` assertions; both delayed scenarios share their assertions. The move fixture retains the real MobX mutation path.

## Actual verification

Environment: Node 24.21.0, pnpm 8.15.4, pinned RAC 1.21.1, Playwright's installed Chromium 153 (revision 1243). Dependencies installed with `pnpm install --frozen-lockfile`; no dependency or lockfile changes.

| Check | Actual result |
| --- | --- |
| `pnpm --dir ui test:run` | Passed: 9 files, 58 tests passed, 1 existing skipped test. |
| `pnpm --dir ui build` | Passed, including TypeScript checking of the stories. Existing large-chunk and Tailwind sourcemap warnings remain. |
| `pnpm --dir ui build-storybook --disable-telemetry` | Passed. Existing missing-MDX, ThemeDecorator docgen, and chunk-size warnings remain. |
| Story interaction execution | Served the built Storybook locally and executed all four `play` functions in Chromium. Checked each Storybook `storyFinished` result: `success`; no browser errors in those stories. This was browser execution, not inferred from the build. |
| Layout | Measured row offsets of 0/24/48px at a 16px root font. Same-depth title spans align across parents/leaves, every leading button measures 24px, and rows measure 42px including the permanently reserved border. Selection does not move title positions or row geometry. |
| Light/dark states | Actual pointer hover, pointer down/up, selection, selected hover/press, and keyboard focus matched the agreed palette. Verified selection shadow, gray border, pink marker, slate focus ring, and white selected dark-row icons after button transitions settle. |
| Narrow sidebar and menus | Checked a 240px browser viewport with a long child title. Title truncates; drag/chevron columns and 16px type icon remain fixed. Page actions are accessible and open. Also opened/closed a row menu with keyboard Enter/Escape. |
| Tree keyboard behavior | ArrowLeft/ArrowRight collapse/expand, ArrowDown navigation, Space selection, and visible keyboard focus passed. |
| Keyboard drag/drop | Measured purple insertion indicators at levels 1/2/3 with start offsets of 16/40/64px and zero layout height. Verified subtree enclosure/alignment, legal cross-parent movement, rejection of cycle/over-depth targets, and Escape cancellation without layout jumps. |
| Pointer drag/drop | Actual native pointer drags inserted a root leaf at root/child/grandchild depths and exercised on-item subtree feedback. Before-drop row geometry stayed fixed. Releasing outside the collection cancelled without changing the hierarchy or leaving feedback. Native pointer Escape caveat below. |
| Forced colors | Chromium forced-colors emulation preserved a 2px solid keyboard focus outline and visible system-color insertion/subtree feedback. |
| Reusable tree story | Expanded all three levels in the shared TreeGridList story and confirmed 24px depth increments. |
| Full application | Passed on the subsequent fresh isolated startup: held the real hierarchy response until the deep-linked page loaded; verified default expansion, selected deep-linked grandchild, manual child collapse, read/edit/read preservation, and reload reset. Owned test pages were deleted afterward. |
| Final scope/diff review | `git diff --check` passed. No dependency, backend source, move-rule, global theme, generic button, or navigation changes. |

Browser measurements and supplemental input checks used the repository's existing Playwright installation with temporary scripts outside the repository; no new test framework or permanent configuration was added. The persistent regression assertions are in the store tests and interaction stories.

## Validation limitations and review findings

1. **Initial application blocker resolved on a fresh startup.** The first validation-owned stack initially reported healthy, then exited with `System.Exception: Source not found!!` in [ProseMirror](../../../prose/Prose.cs), during development documentation initialization. Built the existing Prose bundle with `pnpm --dir prose build` and used `aspire resource server rebuild`; compilation succeeded, but that stack still failed startup and was stopped. When the user subsequently requested a running app, a fresh `aspire start --isolated` succeeded with the generated bundle already present. Both resources stayed healthy, and `/api/v1/auth` returned 200. The formerly blocked application smoke test then passed using a separate browser context and owned hierarchy. Generated artifacts alone resolved the startup issue; no backend source/configuration changes were made. The smoke context explicitly allowed the local development certificate, and all owned pages were deleted in cleanup. The new stack was left running for the user, and the shared browser was opened to development login.
2. **Native pointer Escape needs interactive confirmation.** Keyboard drag Escape and pointer cancellation outside the collection passed. In an additional headless native pointer-drag attempt, synthetic Escape (and a CDP `dragCancel` attempt) left two subtree feedback spans visible. This run cannot establish interactive browser Escape behavior. The existing custom boundary calculation and RAC drag/drop handlers remain unchanged; no corrective listener or duplicate drag state was added. Confirm native pointer Escape interactively and compare with the baseline before treating it as a regression or expanding this fix.
3. **Review corrections completed.** Browser execution exposed RAC's chevron accessible name composition via `aria-labelledby`; semantic story queries now match its label prefix, preserving the library's accessibility contract. The story providers now share the same OrgCtx as WorkspaceCtx, removing the previous fixture mismatch. Permanent border space and local inherited button colors were confirmed by measurements and computed styles.
4. **Public API review completed.** Verified the pinned RAC level variable and state attributes. Its expansion toggles retain the complete expanded-key set, including hidden descendants; stored collapse preferences therefore survive ancestor toggles. Collection composition, slots, `useDragAndDrop`, `onMove`, `getPageDropOperation`, and business constraints remain authoritative.

Remaining validation is limited to interactive native-pointer Escape confirmation. The application smoke blocker is resolved; native-pointer Escape is not recorded as passed browser behavior.


## Browser feedback follow-up — 2026-10-04

The user requested less leading whitespace, removal of the six-dot drag indicator, and even spacing around the selected marker and icon/title. The page-type icon now occupies the existing accessible `slot="drag"` button, replacing both the visible grip and the separate standalone icon. Row pointer dragging stays on RAC's tree item, and keyboard users focus the page icon to initiate the same drag action. Logical leading padding and title padding give an 8px gap between the marker, chevron footprint, page-icon footprint, and title text on a selected parent row. Leaf placeholders retain same-depth title alignment, and hierarchy indentation stays 24px.

Verified the live application's selected StepWise row: all three leading gaps measured **8px**, and no grip icon remained. Re-ran the unit suite (58 passed, 1 existing skipped), UI build, and Storybook build. Browser checks again passed in light/dark themes, including row/title geometry, narrow-sidebar menus, keyboard navigation and drag initiation through the page icon, pointer insertion at all depths, subtree feedback, cancellation outside the tree, legal cross-parent moves, forced colors, and the shared tree story. All four story `play` functions ran successfully during those browser checks. The previously documented native-pointer Escape limitation remains separate.

The user inspected the updated running application and confirmed that the changes look great. Review found no dependency, interaction-state, or drag/drop business-rule changes. The app remains running for the user; the temporary static Storybook server was stopped after verification.

## Submitted review feedback — 2026-10-04

- **P2: pressed dark-row contrast — resolved.** Unselected pressed rows now pair the agreed stone-200 background with gray-900 foreground in [TreeGridList.css](../../../ui/src/components/TreeGridList/TreeGridList.css). RAC delays selection until pointer release for draggable rows, so the pressed foreground must be readable independently of selection. Actual pointer-down checks confirmed gray-900 title and inherited icon colors in both themes; selected dark rows still use zinc-600/white.
- **P3: fixture polling retention — resolved.** [PageList.stories.tsx](../../../ui/src/components/widgets/PageList/PageList.stories.tsx) uses Storybook's `beforeEach` hook and public `spyOn` API to replace `WorkspaceCtx.workflowRefresh` with a resolved no-op before constructing a fixture. The hook returns mock cleanup. Each fixture retains its fresh real stores without starting the application's perpetual polling loop, and production polling remains unchanged.

Validation after these corrections: the unit suite passed (58 passed, 1 existing skipped), UI and Storybook builds passed, and all four interaction stories completed successfully in Chromium. Supplemental browser checks passed for light/dark pressed title and icon contrast, selection precedence, geometry, keyboard navigation, menus, keyboard/pointer dragging, forced colors, and the reusable tree story. A single browser switched through all four Page list stories and back to Default: every render had a fresh workspace, exactly one intercepted constructor refresh call resolving immediately, and no active one-second timers. Switching to the reusable tree story confirmed the original refresh method was restored and no polling timers remained. Timer instrumentation tracked outstanding timers rather than counting historical Storybook assertion timeouts.

Final diff review and `git diff --check` passed. Both submitted comments are addressed; no new validation blockers arose. The previously documented interactive native-pointer Escape check remains pending. The application stays running for the user; the validation-only Storybook server was stopped afterward.

## Page-switch line investigation — 2026-10-04

The user reported a thin white vertical line at the far-left edge of an unselected row after changing pages. Clicked through the live application's Prose.Net, MCP page search, Workflow engine, and StepWise UI pages in a separate authenticated Chromium context. Checks at normal and enlarged root font sizes and device scale factors 1 and 1.5 did not reproduce the line. Inspected row state attributes, borders, focus outlines, and pseudo-elements: deselected rows had transparent borders, no selection pseudo-element, and no drop boundaries. No source changes were made for this report.

Browser caret browsing is a hypothesis, not an established diagnosis. A separate disposable Chromium profile with caret browsing enabled also did not reproduce the screenshot's line. Asked whether the line blinks/disappears and which browser displays it; reproduction in the affected browser is still needed before choosing a fix. The shared browser remains at development login, so these checks do not inspect the user's unshared affected tab. This report remains open; the running application was left available.
