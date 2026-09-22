# React Aria modernization execution plan

Status: Agreed plan; ready for implementation. No implementation has started.  
Start date: 2026-09-22.

This is the complete implementation handoff. Read the repository instructions and [research report](./README.md) for supporting evidence and sources. This plan incorporates the user's scope decisions and supersedes the earlier five-phase research proposal. Execute all seven phases; the foundational control pilot is an intermediate milestone, not the end of the task.

## Confirmed decisions and scope

- **Complete migration:** dependencies, styling infrastructure, typed slots/providers, shared controls, tag selection, runbook search, and runbook hierarchy.
- **Preserve and polish:** retain the compact layout and visual identity; correct inconsistent spacing, states, and accessibility. No visual redesign.
- **Modern browsers:** adopt Tailwind 4 and its browser floor of Safari 16.4+, Chrome 111+, and Firefox 128+.
- Keep React 18, MobX, React Router, and the current editor libraries.
- Use pnpm and the existing checkout. Preserve unrelated changes and existing research documents.
- Backend changes, React 19, editor-library upgrades, a new design system, and wholesale conversion of ordinary CSS are excluded.
- Retain hooks for custom editor DOM, resize handles, and other interactions where components do not provide a simpler fit. A complete migration does not mean eliminating every hook.

## Architecture and conventions

| Layer | Responsibility |
| --- | --- |
| React Aria Components (RAC) | Accessible interactions and transient control state. |
| RAC contexts, slots, Provider, and useContextProps | Typed compound-control composition, including prop/ref delivery and merging. |
| Tailwind Variants | Shared style recipes, real design axes, and multipart styling. |
| Thin StepWise wrappers | Product defaults while preserving RAC's API. |
| Existing MobX stores | Domain data, persistence, navigation-related application state, and business rules. |

Keep related recipes with their component family. Use plain classes for simple layout, and retain CSS for editor content, typography, structural selectors, and animations where clearer. Introduce only a small semantic palette for surface, text, border, accent, danger, and focus.

Wrapper requirements:

1. Inherit public RAC props, destructure design-only props, and forward refs under React 18.
2. Preserve static and function `className`, `style`, and `children` using `composeRenderProps` where wrapping is required. Spread other props before applying composed classes.
3. Preserve RAC behavior slots, event composition, controlled/uncontrolled state, and native styling props. Rename the button's visual `style` axis to `appearance`.
4. Prefer RAC state selectors for hover, press, disabled, selected, and focus-visible styles. Do not mirror these states into application state for styling.
5. Merge caller Tailwind overrides once. Retain the existing [cn helper](../../../ui/src/util/cn.ts) for ordinary application composition; avoid merging recipe output redundantly.
6. Supplying `className` replaces RAC's default class. Preserve temporary legacy styling hooks or migrate their selectors in the same change.

Use RAC Text/TextContext and a small typed context for the custom Tabler icon wrapper. Supply contexts through RAC Provider where a compound control needs descendant defaults. Preserve named/default slots, explicit local overrides, and refs, including the icon wrapper's cloned-child path if retained. Review content inheritance boundaries explicitly when replacing Spectrum ClearSlots.

RAC slot values are typed; parent/child slot names are not automatically checked against each other. Tailwind Variants slots compute classes and do not automatically connect to RAC's behavior or context slots. Do not introduce a generic StepWise slot framework.

## Dependencies and sequencing

Phases 1–4 are sequential. Phase 5 has independent control-family workstreams after the foundational APIs settle. The three feature changes in phase 6 can proceed independently after phase 5. Phase 7 integrates and verifies all work. These describe task dependencies, not a requirement to delegate work.

The researched package targets are RAC 1.21.1, React Aria 3.52.1, React Stately 3.50.0, Tailwind 4.3.3, Tailwind Variants 3.3.1, tailwind-merge 3.7.0, and the RAC Tailwind plugin 2.2.0. Verify published compatibility when installing and record the exact installed versions. Avoid unrelated upgrades or blindly replacing the set with every package's latest version. Align the Tailwind Vite integration with the selected Tailwind release.

RAC still supports React 18. Align directly imported `@react-types/*` or replace them with supported public exports. Do not use dependency overrides to hide incompatible copies. Tailwind Variants' published metadata and README differ about merging dependencies; preserve the explicit matching merge dependency while the app's `cn` helper uses it, and validate the installed artifact.

## Phase 1 — Establish the baseline

1. Inspect the current checkout and record existing changes before editing.
2. Repair the seven story fixtures documented in the [previous Vite/Storybook review](../2026-09-22-vite-upgrade/README.md): Dialog title slot, EChart options, StepListItem context, and router setup for RunbookActivityList, the two RunbookList previews, and Designer. Keep repairs focused on fixtures and required rendering behavior.
3. Run existing tests and production builds. Historical successes in the work records are not current validation.
4. Capture representative light/dark views of buttons, fields, tabs, overlays, schema forms, tags, runbook hierarchy, and the editor. Include a narrow layout.
5. Inventory shared-control consumers and identify obsolete implementations that should be removed rather than ported.

Reference [AlertDialog's TriggerInteractions story](../../../ui/src/components/AlertDialog/AlertDialog.stories.tsx) for semantic queries, keyboard input, callback counts, Escape dismissal, and focus restoration.

**Completion gate:** existing tests/builds pass and affected stories render reliably. Record any remaining unrelated baseline failures explicitly; do not report them as migration regressions or silently skip affected features.

## Phase 2 — Upgrade React Aria, preserving styles

Depends on phase 1.

1. Update the Aria/Stately package set and directly imported types. Remove the pinned autocomplete alpha if its lack of consumers is confirmed.
2. Repair API, generic-type, and collection compatibility issues. In particular, use the appropriate GridList child components instead of ListBoxItem inside GridList.
3. Correct wrapper render-prop handling and prop spread order while retaining existing styling hooks.
4. Preserve useful `useAsyncList`, `useListData`, and custom interaction hooks. Adopt supported public exports; root imports remain valid, and subpath imports do not require a blanket import rewrite.
5. Verify overlay ownership and existing AlertDialog behavior after the upgrade.

Critical files: [UI manifest](../../../ui/package.json), [lockfile](../../../pnpm-lock.yaml), [Button](../../../ui/src/components/Button/Button.tsx), [Input](../../../ui/src/components/TextField/Input.tsx), [TextArea](../../../ui/src/components/TextField/TextArea.tsx), [Popover](../../../ui/src/components/Popover/Popover.tsx), [Tabs](../../../ui/src/components/Tabs/Tabs.tsx), [TreeGridList](../../../ui/src/components/TreeGridList/TreeGridList.tsx), and [RunbookActivityList](../../../ui/src/components/widgets/RunbookActivityList/RunbookActivityList.tsx).

**Completion gate:** type checking, builds, existing tests, and representative button/field/collection/overlay interactions pass on the upgraded dependencies.

## Phase 3 — Upgrade Tailwind and establish styling conventions

Depends on phase 2.

1. Adopt Tailwind 4's Vite integration, compatible merge tooling, Tailwind Variants, and the React Aria Tailwind plugin.
2. Preserve the custom font-size scale, compact dimensions, typography, and explicit class-driven dark mode. Keep system/light/dark user preferences working through the existing ThemeStore.
3. Replace the PostCSS/nesting pipeline deliberately. Check nested selectors and `@apply` in independently imported stylesheets, including `@reference` where needed.
4. Preserve typography customizations, review plugin usage, and remove the old container-query plugin where superseded by Tailwind 4.
5. Introduce the small semantic palette. Check border, shadow, radius, ring, and outline changes, including the `outline-none`/`outline-hidden` distinction and forced colors.
6. Preserve intrinsic layout and local scroll ownership. Do not introduce viewport subtraction or parent/child magic-number coordination.

Critical files: [Vite config](../../../ui/vite.config.ts), [Tailwind config](../../../ui/tailwind.config.cjs), [PostCSS config](../../../ui/postcss.config.js), [main CSS](../../../ui/src/main.css), [global styles](../../../ui/src/components/styles/global.css), [ThemeStore](../../../ui/src/stores/Theme.ts), [class merging](../../../ui/src/util/cn.ts), and [Storybook configuration](../../../ui/.storybook).

**Completion gate:** UI and Storybook build with the new pipeline and preserve the intended appearance in both themes, including editor prose and narrow layouts.

## Phase 4 — Migrate typed composition and foundational controls

Depends on phase 3. Update shared slot producers and consumers as a coordinated change so defaults do not disappear midway through the migration.

1. Replace Spectrum SlotProvider/useSlotProps with RAC Provider and typed contexts in buttons, toggles, badges, text, icons, and content boundaries.
2. Use RAC TextContext and a small typed icon context consumed with `useContextProps`. Preserve named/default slots, local overrides, forwarded refs, and nested-provider behavior. Implement only the context resets needed at the current Content boundary.
3. Share a button recipe between Button and ToggleButton. Keep selection behavior in RAC ToggleButton. Rename the visual `style` prop to `appearance` and update every consumer, including workflow/editor action buttons and activity controls.
4. Share field styling between Input and TextArea while retaining convenient TextField composition and typed refs. Keep input/textarea behavior and labels distinct where appropriate.
5. Remove obsolete ActionButton and legacy input implementations after checking consumers and migrating useful stories. Avoid compatibility aliases with no remaining consumers.
6. Exercise static/function classes and children, native style, refs, provider overrides, and trigger context through representative stories.

Critical files: [Button](../../../ui/src/components/Button/Button.tsx), [button props](../../../ui/src/components/Button/Props.ts), [ToggleButton](../../../ui/src/components/ToggleButton/ToggleButton.tsx), [Icon](../../../ui/src/components/Icon/Icon.tsx), [Text](../../../ui/src/components/Text/Text.tsx), [Badge](../../../ui/src/components/Badge/Badge.tsx), [Content](../../../ui/src/components/Content/Content.tsx), [TextField family](../../../ui/src/components/TextField), [legacy input family](../../../ui/src/components/Input), [ActionButton](../../../ui/src/components/ActionButton), [legacy button recipes](../../../ui/src/components/LegacyButton), and [component exports](../../../ui/src/components/index.ts).

**Completion gate:** foundational controls retain their design variants and accessible behavior; typed slot values, named/default slots, explicit overrides, nested boundaries, function props, and refs work. Icon-only buttons have meaningful accessible names.

## Phase 5 — Migrate remaining controls and form integration

Depends on phase 4. The two control-family workstreams can proceed independently once shared recipes and wrapper APIs are stable:

- **Selection and collections:** checkbox, radio, switch, tabs, select/list items, GridList, and tables.
- **Overlays:** popover, tooltip, menu, dialog, modal, and alert dialog.

For each family:

1. Use recipes for actual design axes or multipart styling; use simple classes otherwise.
2. Remove corresponding legacy/global selectors in the same change. Explicitly eliminate Table CSS's effect on every popover and ToggleButton CSS's effect on every pressed element.
3. Preserve keyboard navigation, selection, labels, disabled states, and appropriate focus styles.
4. Preserve controlled and uncontrolled overlay ownership, Enter/Escape behavior, and focus restoration. Do not reintroduce the AlertDialog default-open-state bug.

Then finish the shared integration points:

- Integrate Label, description Text, and FieldError consistently. Keep RJSF in charge of schema validation: map its errors to RAC invalid state and accessible descriptions, with ARIA validation behavior at that boundary. Do not introduce competing browser validation or change submission behavior.
- Compose RAC and React Router links as one interactive element using the current rendering API. Preserve hrefs, modifier-click behavior, and focus.

Critical files: [shared components](../../../ui/src/components), [SchemaForm templates and widgets](../../../ui/src/components/SchemaForm/SchemaForm.tsx), [SwAlertDialog](../../../ui/src/components/AlertDialog/AlertDialog.tsx), [Link wrapper](../../../ui/src/components/Link/index.tsx), [Login screen](../../../ui/src/screens/Login.tsx), [Registration screen](../../../ui/src/screens/auth/Registration.tsx), [Table CSS](../../../ui/src/components/Table/Table.css), and [ToggleButton CSS](../../../ui/src/components/ToggleButton/ToggleButton.css).

**Completion gate:** keyboard navigation, selection, schema validation/submission, dismissal, and focus restoration pass. Migrated controls no longer depend on conflicting global styling rules.

## Phase 6 — Simplify feature compositions

Depends on phase 5. These three changes can proceed independently.

### Tag selection

- Replace manual single-select ComboBox/TagGroup coordination with multi-select ComboBox and TagGroup.
- Preserve the selected-item domain contract while deriving controlled key values without mutating caller arrays.
- Retain selected labels/items when asynchronous result sets change or omit a selected item. Preserve filtering and read-only behavior.
- Replace placeholder accessible labels with meaningful labels.
- Cover removal, clear, duplicate prevention, loading/empty states, and keyboard interaction.

Critical files: [TagField](../../../ui/src/components/TagField/TagField.tsx), [UserTagField and UserTagFieldView](../../../ui/src/components/widgets/UserTagField/UserTagField.tsx), and their colocated stories.

### Runbook hierarchy

- Replace nested GridLists with RAC Tree, using a single hierarchy and explicit expansion/selection ownership.
- Preserve the currently visible hierarchy through initial expansion, plus navigation, row menus, hover preloading, drag previews, and before/after/on drops.
- Keep domain ownership in RunbookList and reuse RunbookStore's `moveRunbook`; preserve maximum depth, cycle prevention, and no-op move restrictions.
- Move hooks currently inside item-render callbacks into proper row components.
- Verify domain changes appear correctly through MobX and that keyboard/pointer drag/drop enforce the same constraints.

Critical files: [TreeGridList](../../../ui/src/components/TreeGridList/TreeGridList.tsx), [tree styling](../../../ui/src/components/TreeGridList/TreeGridList.css), [RunbookList](../../../ui/src/components/widgets/RunbookList/RunbookList.tsx), [RunbookItemMenu](../../../ui/src/components/widgets/RunbookList/RunbookItemMenu.tsx), and [RunbookStore/moveRunbook and hierarchy properties](../../../ui/src/stores/Runbook.ts).

### Runbook search

- Use an accessible trigger and RAC trigger-width CSS with correct box sizing instead of resize observation and manual width offsets.
- Preserve asynchronous search, sanitized result previews, active-runbook loading, and navigation.
- Render loading/empty results as appropriate non-actionable content; selecting an empty-state placeholder must never navigate.
- Verify opening, keyboard selection, dismissal, focus return, and layout at narrow widths.

Critical file: [RunbookSearchBar, RunbookSearch, and RunbookSearchComboBox](../../../ui/src/components/widgets/RunbookSearch/RunbookSearch.tsx).

**Completion gate:** all three feature workflows pass with keyboard and pointer input, including selected tags surviving async result replacement and hierarchical drag/drop preserving business constraints.

## Phase 7 — Complete integration and cleanup

Depends on all phase 6 work.

1. Remove unused styles, exports, compatibility adapters, and dependencies. Remove Spectrum utilities only if all consumers are gone; observer utilities elsewhere are separate consumers from slots.
2. Document intentional remaining hook usage and the wrapper/context/recipe conventions in the [UI README](../../../ui/README.md), replacing its obsolete Vue description.
3. Add Storybook compilation to the existing [build workflow](../../../.github/workflows/build.yaml). Keep compilation distinct from browser interaction validation.
4. Run the final validation matrix below, including authenticated application flows. Use repository Aspire guidance when starting the app.
5. Update phase status and actual evidence in [README](./README.md), and lessons/follow-ups in [retro](./retro.md). Record material deviations and unresolved limitations honestly.

**Completion gate:** all in-scope work is complete, checks are recorded, and any legitimate exceptions are explicit. Do not mark a phase complete based only on successful compilation when its gate requires interaction checks.

## Validation matrix

Run appropriate checks after each affected phase and all checks at integration:

- `pnpm --dir ui test:run`
- `pnpm --dir ui build`
- `pnpm --dir ui build-storybook --disable-telemetry`
- Confirm a reproducible lockfile with `pnpm install --frozen-lockfile` after dependency work.
- Execute behavioral story checks in a real browser; a Storybook build does not run those checks.

Use semantic queries and realistic interactions, following the existing AlertDialog interaction story. Add focused regression coverage for wrapper render-prop composition, async selection reconciliation, and tree drop constraints. Test behavior rather than generated class-string snapshots. Keep pure domain tests near their feature; keep browser interaction stories near their controls.

| Area | Required evidence |
| --- | --- |
| Controls | Enter/Space activation, disabled behavior, string/function classes and children, native style, forwarded refs, named/default slots, explicit overrides, and nested context boundaries. |
| Collections | Arrow-key navigation, typeahead, selection, disabled items, and appropriate accessible labels. |
| Forms | Labels/descriptions/errors, read-only and disabled fields, input/textarea refs, schema errors, and unchanged submission behavior. |
| Overlays | Trigger context, controlled/uncontrolled operation, Escape/outside dismissal as appropriate, action callback counts, and focus restoration. |
| Features | Async tag selections, tag removal, runbook search and empty results, navigation, tree expansion, and keyboard/pointer drop constraints. |
| Appearance | Representative light/dark and narrow layouts, forced colors, keyboard focus, editor prose, and representative touch interaction. |
| App integration | Authenticated login/schema forms, runbook selection and movement, user tags, menus/dialogs, and editor controls. |

Use populated deterministic fixtures where possible. An empty database can validate empty states but is not evidence of populated hierarchy/search behavior. Preserve external-state boundaries during verification; use development/test data for mutations.

## Execution and reporting

Proceed through the complete plan, making routine implementation decisions autonomously. Communicate meaningful findings and concrete blockers. Do not reopen the confirmed scope, browser, or visual-direction decisions unless evidence reveals a material incompatibility.

Keep the work record current with actual commands, outcomes, browser evidence, and remaining limitations. The final handoff should summarize what changed and what was verified. Do not commit, push, or publish unless separately requested.
