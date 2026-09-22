# React Aria modernization research

Status: Complete.  
Researched: 2026-09-22.

**Execution handoff:** follow [the agreed seven-phase plan](./plan.md). It includes the confirmed scope, architecture, dependencies, critical files, and validation gates. This README retains the supporting research and tracks implementation progress.

Confirmed choices: complete migration, preserve the compact design with targeted polish, and adopt Tailwind 4's modern browser requirements. React 18 remains in place.

## Recommendation

Standardize shared controls on **React Aria Components (RAC), its typed context/slot composition, thin StepWise wrappers, and Tailwind Variants**. Preserve hooks for custom editor, resize, and drag/drop interactions where they serve a concrete purpose. Keep CSS for typography, editor content, structural selectors, and animations where it remains clearer.

This is primarily consolidation: RAC is already used throughout the UI. The largest benefits are reliable composition, fewer competing styling conventions, and replacing custom interaction machinery with capabilities added since RAC 1.0.

Upgrade the React Aria packages first while preserving existing styling. Then upgrade Tailwind separately and establish the button/field styling pattern before migrating the other controls. React 18 can remain throughout this work.

## Codebase findings

An import scan of production TypeScript/TSX under [the UI source](../../../ui/src) found 40 files importing RAC, 21 importing React Aria hooks/utilities, six importing React Stately, and nine importing Spectrum utilities. These sets overlap and include type-only or unused imports; they are a dependency footprint, not a count of distinct controls. There are 27 CSS files and 45 story files.

| Area | Evidence | Implication |
| --- | --- | --- |
| Existing component layer | [Button](../../../ui/src/components/Button/Button.tsx), [ToggleButton](../../../ui/src/components/ToggleButton/ToggleButton.tsx), [TextField](../../../ui/src/components/TextField/TextField.tsx), [Select](../../../ui/src/components/Select/Select.tsx), [Tabs](../../../ui/src/components/Tabs/Tabs.tsx), menus, overlays, checkbox, radio, switch, tables and lists already use RAC. | Keep and improve the local wrappers. A new component library or wholesale rewrite would duplicate work. |
| Button duplication | [Current button recipes](../../../ui/src/components/Button/Button.tsx), [legacy recipes](../../../ui/src/components/LegacyButton/Button.tsx), and [ActionButton](../../../ui/src/components/ActionButton/ActionButton.tsx) implement overlapping styling/behavior. ToggleButton still uses the legacy recipes. | One shared recipe can style RAC Button and ToggleButton. Check actual consumers before retaining ActionButton: the scan found stories and an app import, but no app JSX usage. |
| Render-prop composition | Button and [Input](../../../ui/src/components/TextField/Input.tsx) pass caller `className` into `cn`/`clsx`, although RAC allows a function. Button puts function children inside SlotProvider instead of letting RAC evaluate them. [Popover](../../../ui/src/components/Popover/Popover.tsx) also sends `className` through `clsx`. [Tabs](../../../ui/src/components/Tabs/Tabs.tsx) spreads props after computed classes. | Some accepted props are dropped or replace the wrapper styles. Use `composeRenderProps`; retain caller callbacks, children, refs, slots, and native styling props. These observations are from source inspection, not newly executed reproductions. |
| Prop naming | [Button props](../../../ui/src/components/Button/Props.ts) replace native `style` with `'fill' \| 'outline'`. | Rename this axis to `appearance`; keep `style` available for RAC's native object/function contract. Update call sites in the same migration. |
| Fields | [Legacy inputs](../../../ui/src/components/Input/TextField.tsx) and [SearchField](../../../ui/src/components/Input/SearchField.tsx) coexist with RAC fields; [Input](../../../ui/src/components/TextField/Input.tsx) and [TextArea](../../../ui/src/components/TextField/TextArea.tsx) duplicate styles. Legacy field consumers found by the scan are primarily stories. | Consolidate around RAC TextField/SearchField/Input/TextArea, a shared field recipe, Label, description Text, and FieldError. Remove unused implementations rather than porting them automatically. |
| Global styling effects | [Table CSS](../../../ui/src/components/Table/Table.css) gives every `.react-aria-Popover` a pink `!important` shadow. [Toggle CSS](../../../ui/src/components/ToggleButton/ToggleButton.css) styles every `[aria-pressed="true"]`. [Main CSS](../../../ui/src/main.css) adds parent-level button/tab overrides. | Scope styles to their owners. Tailwind Variants cannot resolve CSS specificity or imported stylesheet conflicts; remove old rules as each control migrates. |
| Icon/text coordination | [Icon](../../../ui/src/components/Icon/Icon.tsx), [Text](../../../ui/src/components/Text/Text.tsx), buttons and other components use Spectrum SlotProvider/useSlotProps. | Prefer RAC Text/TextContext and a small typed IconContext consumed with `useContextProps` where shared icon defaults are useful. RAC's Provider can supply both contexts. Tailwind Variants slots produce their classes; they do not replace context delivery. |
| Tag selection | [TagField](../../../ui/src/components/TagField/TagField.tsx) manually combines single-select ComboBox and TagGroup, mutates `tagItems`, manages opening through an effect, and uses placeholder accessible labels (`foo`). | Modern multi-select ComboBox is a strong candidate for simplification and meaningful label repair. |
| Runbook hierarchy | [TreeGridList](../../../ui/src/components/TreeGridList/TreeGridList.tsx) recursively nests GridLists, uses ListBoxItem inside them, and shares selection through MobX context. [RunbookList](../../../ui/src/components/widgets/RunbookList/RunbookList.tsx) adds navigation and business-specific drop rules. | Evaluate RAC Tree with one collection and explicit expanded/selected state. Preserve depth limits, cycle prevention, before/after/on drops, navigation, and menus. |
| Search sizing | [RunbookSearch](../../../ui/src/components/widgets/RunbookSearch/RunbookSearch.tsx) observes trigger width and writes a menu width with an added six pixels. | Prefer RAC's `--trigger-width` variable with matching box sizing. Verify which element is the trigger before replacing the current sizing. |
| Routing | [Link wrapper](../../../ui/src/components/Link/index.tsx) exports RAC and router links separately; [Login](../../../ui/src/screens/Login.tsx) nests a router link inside an RAC link without an href. | Compose one link using RAC's current `render` API and the existing React Router 6 link. Verify href, modifier-click, and focus behavior. |

## Current packages and compatibility

Installed versions are from [the lockfile](../../../pnpm-lock.yaml) and [UI package manifest](../../../ui/package.json). Latest versions were checked against the npm registry on the research date, not inferred from documentation examples.

| Package | Installed | Latest observed | Recommendation |
| --- | --- | --- | --- |
| `react-aria-components` | 1.0.1 | 1.21.1 | Upgrade as a dedicated change; review API/type and interaction differences. |
| `react-aria` | 3.31.1 | 3.52.1 | Align with RAC's dependency version; retain needed hooks. |
| `react-stately` | 3.29.1 | 3.50.0 | Align with RAC; retain useful data hooks such as `useAsyncList` and `useListData`. |
| `tailwindcss` | 3.3.3 | 4.3.3 | Separate migration, before broadly adopting the current Tailwind starter patterns. |
| `tailwind-merge` | 2.1.0 | 3.7.0 | Use the 3.x line with Tailwind 4; upstream directs Tailwind 3 users to 2.6.0. |
| `tailwind-variants` | Absent | 3.3.1 | Adopt with the Tailwind 4 styling phase. |
| `tailwindcss-react-aria-components` | Absent | 2.2.0 | Optional convenience plugin; 2.x requires Tailwind 4, while Adobe documents 1.x for Tailwind 3. |

RAC 1.21.1 still declares React 18 compatibility, so React 19 is not a prerequisite. Align directly imported `@react-types/*` with the upgrade or replace them with public component/hook types when available. Inspect dependency resolution rather than forcing overrides across old packages.

The pinned `@react-aria/autocomplete` alpha has no source imports in the scan and is a removal candidate. Spectrum utilities also include resize observers, so changing button slots alone does not make that dependency removable.

Tailwind Variants' current website/README says merging is built in, while published 3.3.1 metadata still declares an optional `tailwind-merge >=3` peer. Keep the explicit matching merge dependency during migration, since the app's [existing `cn` helper](../../../ui/src/util/cn.ts) uses it anyway. Validate against the installed artifact and lockfile.

An alternative considered during research was retaining Tailwind 3 with ordinary CSS, `data-[selected]:...`, or the plugin's 1.x line and a matching merger. The user selected Tailwind 4; the compatibility bridge is not part of the agreed plan.

## What modern React Aria changes

Adobe's [current Tailwind example](https://react-aria.adobe.com/getting-started#tailwind-example) already uses `tv`, shared focus styling, and render-prop composition. The proposed direction follows the library's own examples while preserving StepWise's design.

Relevant additions since this app's version:

- **Multi-select ComboBox:** `selectionMode="multiple"`, `ComboBoxValue`, and TagGroup composition are documented in the [ComboBox guide](https://react-aria.adobe.com/ComboBox#taggroup). Use controlled key values derived from the existing domain items, preserve async loading/read-only behavior, and avoid mutating input arrays. This is more directly applicable to TagField than replacing it with a generic Autocomplete.
- **Tree:** [Tree](https://react-aria.adobe.com/Tree) supplies hierarchy, expansion, selection, and keyboard interactions; tree drag/drop was released in [1.10](https://react-aria.adobe.com/releases/v1-10-0). Its interaction model fits the reorderable runbook hierarchy. The newer [NavigationTree](https://react-aria.adobe.com/NavigationTree) is worth considering for route-only navigation, but Tree is the initial choice here because the existing UI also moves items and exposes row actions.
- **Composition:** [composeRenderProps, contexts, slots, and `render`](https://react-aria.adobe.com/customization) support thin wrappers without throwing away callback props or rebuilding accessibility plumbing. Follow the [React Router Link example](https://react-aria.adobe.com/Link#react-router-example), adapted to the installed `react-router-dom` package.
- **Package organization:** [1.17 consolidated hook dependencies and added subpath imports](https://react-aria.adobe.com/releases/v1-17-0). Prefer supported public exports; subpaths can improve build parsing, but measure before claiming app bundle savings. Root imports remain supported.
- **State styling:** [data attributes](https://react-aria.adobe.com/styling) represent hovered, pressed, selected, disabled, focus-visible, and overlay transition states. Prefer RAC interaction state on RAC controls, including for touch/keyboard consistency.

Hooks remain a supported customization layer. Keep `useMove` for resize handles and hooks integrating with editor-controlled DOM unless a component demonstrably simplifies that specific use case.

## Typed slots and providers

RAC's current composition system is a better replacement for the existing Spectrum slot utilities than a new general-purpose StepWise provider. This deserves an explicit place in the architecture, alongside components and recipes.

The published declarations were compared for **RAC 1.0.1 and 1.21.1**, and for the installed **Spectrum utils 3.10.0**:

- Spectrum's `SlotProvider(props: any)` is untyped at the provider boundary; `useSlotProps<T>` does not make its supplied slot values type-safe.
- RAC provides component-specific contexts such as `TextContext`, `ButtonContext`, and `InputContext`, with values based on their component props and refs.
- RAC's `Provider` types each `[Context<T>, T]` pair. It supplies several contexts without manually nesting providers.
- A context value can provide named `slots`; `DEFAULT_SLOT` covers children without an explicit slot. `useContextProps` selects the slot and merges local props and refs with context. `useSlottedContext` reads a slot without that merge.
- These typed concepts **already existed in RAC 1.0.1**. The app largely retained Spectrum's older utilities instead of adopting them. Current RAC adds the documented `react-aria-components/slots` subpath and broader component/customization APIs; it would be inaccurate to present typed providers as entirely new since the pinned version.
- There is a boundary to the typing: current slot dictionaries are `Record<string | symbol, T>` and `slot` is broadly string-based. Slot **values** are typed; TypeScript does not automatically prove that each JSX child's slot name exists in its ancestor provider, or that all required children are present.

For StepWise, use RAC Text or a compatible wrapper consuming TextContext. For the existing custom Tabler icon wrapper, define a small context using `ContextValue<IconProps, SVGSVGElement>` and consume it with `useContextProps`, forwarding the merged props/ref to the SVG. Handle the existing cloned-child path deliberately if it remains needed. RAC has no universal icon context that automatically configures arbitrary third-party SVGs.

Conceptually, a compound control can supply recipe output through typed contexts like this (illustrative, not implemented):

```tsx
<Provider values={[
  [TextContext, {slots: {label: {className: styles.label()}}}],
  [IconContext, {slots: {icon: {size: iconSize, className: styles.icon()}}}]
]}>
  {children}
</Provider>
```

The text/icon wrappers consume their matching slots; the surrounding RAC control still owns interaction behavior. Use default slots where appropriate to preserve existing un-slotted child call sites. Simple controls can continue using explicit props; add a provider only when a compound control actually needs to configure descendants.

When replacing Spectrum `ClearSlots`, review the intended boundary explicitly. RAC documents `slot={null}` to opt out of inherited slot props on components implementing SlotProps, and contexts can be reset locally. Do not assume Spectrum and RAC nesting/reset behavior is interchangeable.

The roles are complementary: **Tailwind Variants computes typed style recipes; RAC contexts/slots deliver typed props and refs; RAC components implement accessible interactions.** Tailwind Variants slot names do not automatically connect to RAC slots.

Sources: [RAC customization guide](https://react-aria.adobe.com/customization#contexts), [1.21.1 slot exports](https://unpkg.com/react-aria-components@1.21.1/dist/types/exports/slots.d.ts), [1.21.1 utilities declarations](https://unpkg.com/react-aria-components@1.21.1/dist/types/src/utils.d.ts), [1.0.1 declarations](https://unpkg.com/react-aria-components@1.0.1/dist/types.d.ts), and [Spectrum utils 3.10.0 declarations](https://unpkg.com/@react-spectrum/utils@3.10.0/dist/types.d.ts).

## Styling and wrapper conventions

Use `tv()` where there are real design axes: button size/tone/appearance, selected toggle state, field density, and multipart controls. `VariantProps` can derive prop unions; compound variants express combinations without nested maps. Use plain classes for straightforward layout and one-off elements.

For multipart controls, Tailwind Variants slots can name root, input, label, description, error, and icon styling. Those slots are unrelated to RAC's behavior-oriented `slot="increment"`, `slot="selection"`, or `slot="drag"` attributes: keep RAC slots intact.

Recommended wrapper contract:

1. Inherit the public RAC props and forward refs while the app remains on React 18.
2. Destructure design-only props so they never reach the DOM; preserve native `style`.
3. Spread other props first, then apply the composed `className`.
4. Use `composeRenderProps(className, resolved => recipe({size, appearance, className: resolved}))`. Pass through children directly, or compose function children before adding icon/text markup.
5. Share a button recipe with ToggleButton; keep selected state on ToggleButton rather than implementing separate toggle state.
6. Use data selectors for simple interaction styles. Use render state as recipe input when several styles depend on it; do not mirror hover/focus/selection into new React state.
7. Merge caller Tailwind overrides once. Retain `cn` for ordinary app class composition; avoid redundant merging around `tv` output.

Be explicit about **default RAC class replacement**: supplying `className` replaces classes such as `.react-aria-Popover`. Existing CSS often depends on those classes. Retain a legacy hook temporarily or migrate its rules in the same change; blindly adding a recipe can remove styling.

Introduce a small shared token vocabulary for surface, text, border, accent, danger, and focus. Preserve the current dense typography and light/dark appearance. Several styles reference copied theme variables, so audit variable definitions and fallbacks rather than importing an entire demo theme.

Tailwind Variants fits better here than continuing ad hoc maps because shared controls already have multiple axes and styled parts. CVA plus the existing merge helper would also work for simpler single-element recipes; maintaining both recipe libraries would add little value. Adobe's starter components are useful references to adapt individually, not a reason to replace the app shell or install a new design system.

## Implementation progress

Detailed steps and completion gates live in [the execution plan](./plan.md). Update this table and the validation evidence as implementation proceeds.

| Phase | Status |
| --- | --- |
| 1. Establish the baseline | Complete; all documented fixtures repaired and browser-checked |
| 2. Upgrade React Aria, preserving styles | Complete |
| 3. Upgrade Tailwind and establish styling conventions | Complete |
| 4. Migrate typed composition and foundational controls | Complete |
| 5. Migrate remaining controls and form integration | Complete |
| 6. Simplify tag selection, runbook hierarchy, and search | Complete with focused domain and browser coverage |
| 7. Complete integration and cleanup | Complete |

## Implementation outcome

- Installed React Aria Components 1.21.1, React Aria 3.52.1, React Stately 3.50.0, Tailwind CSS and Vite integration 4.3.3, Tailwind Variants 3.3.1, tailwind-merge 3.7.0, and the React Aria Tailwind plugin 2.2.0. Removed the unused autocomplete alpha, Tailwind 3 PostCSS pipeline, obsolete container-query/forms packages, and unused direct React type packages.
- Replaced Spectrum slot composition with RAC Provider/TextContext and a typed local IconContext. Button and ToggleButton now share a Tailwind Variants recipe; Input and TextArea share a field recipe. Native style, render props, refs, and RAC behavior slots are preserved.
- Removed the obsolete ActionButton, legacy button styles, and hook-based legacy input family. Removed the Table-wide Popover shadow and the global pressed-element ToggleButton rule.
- Integrated labels, descriptions, FieldError, ARIA validation, and RJSF-owned validation. Internal routes now render one RAC/React Router link element.
- Rebuilt tags on multi-select ComboBox without mutating caller arrays, retaining selected items across async result replacement. Rebuilt runbook hierarchy on one RAC Tree with explicit expansion/selection and shared pointer/keyboard drop constraints. Rebuilt search with an accessible trigger, RAC trigger-width sizing, and non-actionable loading/empty content.
- Replaced the obsolete Vue UI README and added separate UI and Storybook compilation steps to CI.

The existing Spectrum dependency remains intentionally because EChart still uses its resize observer. Custom editor and resize hooks also remain intentional; they are not failed component migrations.

## Tailwind migration notes

Tailwind 4 is more than a dependency bump. Its [upgrade guide](https://tailwindcss.com/docs/upgrade-guide) specifies Safari 16.4+, Chrome 111+, and Firefox 128+; the user accepted this browser floor. Relevant local details:

- [Tailwind config](../../../ui/tailwind.config.cjs) preserves the custom font-size scale, typography, and class-driven dark mode used by [ThemeStore](../../../ui/src/stores/Theme.ts).
- The Vite integration replaced the PostCSS pipeline. Independently imported stylesheets using `@apply` reference the global theme explicitly.
- Focus styling uses `outline-hidden` so forced-colors mode receives a native solid outline; adding `forced-colors:outline` would reset Tailwind's outline-style variable to `none`.
- Tailwind 4 supplies container queries directly. The obsolete plugin was removed while editor prose styling and intrinsic layout ownership were preserved.

## Validation and review

Final implementation validation on 2026-09-22:

- Baseline `pnpm install --frozen-lockfile` passed before dependency changes.
- Baseline `pnpm --dir ui test:run` passed 5 tests in 4 files.
- Baseline and final `pnpm --dir ui build` passed; the final command includes `tsc -b` and transformed 8,340 modules.
- Baseline `pnpm --dir ui build-storybook --disable-telemetry` passed after repairing the seven documented fixtures.
- `pnpm install --frozen-lockfile` passed with the migrated lockfile.
- `pnpm --dir ui test:run` passed 14 tests in 6 files, including async tag reconciliation and root-to-child, child-to-root, maximum-depth, cycle, and adjacent no-op runbook drop constraints.
- `pnpm --dir ui build-storybook --disable-telemetry` passed and emitted the static Storybook build.
- `git diff --check` passed.
- The Tailwind Vite plugin emits its current Rolldown sourcemap warning and the existing bundle-size warning. Neither fails the build.

Browser validation used deterministic populated stories and semantic queries. Twelve representative stories covering buttons, fields, tabs, alert dialogs, schema forms, tags, trees, runbook activity/list/search, the designer, and the editor rendered without console warnings, console errors, or page exceptions. The AlertDialog interaction story verified callback counts, Enter/Escape dismissal, and focus restoration. Additional checks covered function render props and forwarded refs, ARIA schema errors, touch-style tag selection/removal/clear, search keyboard selection and focus return, tree expansion/selection, keyboard drag cancellation, a successful pointer move through the real MobX store, activity-list labels/typeahead text, narrow layouts without horizontal overflow, light/dark semantic colors, editor prose, and forced-colors focus outlines.

Feedback validation added a deterministic ten-node runbook fixture with two maximum-depth branches, a movable one-level subtree, and root/child leaves. RAC exposed legal cross-parent insertion targets for both root-to-child and child-to-root moves, omitted cycles, over-depth moves, and adjacent no-ops, and retained accessible drop-target labels. Internal moves now use RAC's `onMove`; `onReorder` is intentionally reserved for same-parent reordering. This target model and the shared domain constraint function are a good fit for the current three-level hierarchy, so RAC Tree remains the recommendation. Drop styling reads RAC's public `DragAndDropContext` directly rather than mirroring transient target state. On-item targets recreate the old parent-plus-visible-descendants boundary from RAC's flattened collection, while insertion indicators use RAC's `--tree-item-level`; browser measurements for adjacent level-three, level-two, and level-one targets were x=80, x=56, and x=32 respectively. Both visuals are out-of-flow overlays: the populated tree remained 418px tall before drag mode, after drag mode started, and while a two-pixel insertion indicator was active. Also browser-checked: selected ToggleButton contrast in the dark theme, TagField error-driven `aria-invalid`, default forced-color adjustment, and a solid two-pixel drop boundary.

The isolated Aspire AppHost brought PostgreSQL, server, and UI resources to healthy state, and development authentication reached the application shell. Populated authenticated runbook flows could not proceed because the server returned HTTP 500 for `/api/v1/orgs/1/runbooks`: `StepWise.Prose.ProseMirror` threw `Source not found!!` from `prose/Prose.cs:145`. This is an existing backend runtime/source-configuration failure outside this UI migration. Per user direction, thorough development-data seeding is deferred to a future effort; it was not recreated here.

The [previous Vite/Storybook review](../2026-09-22-vite-upgrade/README.md) records successful production builds and five tests, plus seven unrelated broken story fixtures and a subsequent AlertDialog repair. Those are historical results, not fresh validation. Fix affected fixtures before treating Storybook as the migration baseline. The existing [AlertDialog interaction story](../../../ui/src/components/AlertDialog/AlertDialog.stories.tsx) is a useful local model.

For implementation, run `pnpm --dir ui test:run`, `pnpm --dir ui build`, and `pnpm --dir ui build-storybook --disable-telemetry`. A Storybook build only proves compilation: execute interaction stories in a browser separately. Use semantic queries and realistic user interactions, as recommended by [React Aria's testing guide](https://react-aria.adobe.com/testing).

Focus behavioral coverage on Enter/Space activation, disabled controls, function class/children composition, menu/select arrow keys and typeahead, field labels/errors, modal Escape/focus restoration, tag removal/async options, and tree keyboard navigation/drop constraints. Compare representative light/dark/mobile views and forced colors. Keep MobX as the owner of domain state; let RAC own transient focus, press, overlay, and collection interaction state.

## Primary sources

- [React Aria getting started and Tailwind example](https://react-aria.adobe.com/getting-started), [styling](https://react-aria.adobe.com/styling), and [customization](https://react-aria.adobe.com/customization).
- [ComboBox](https://react-aria.adobe.com/ComboBox), [Tree](https://react-aria.adobe.com/Tree), [Link](https://react-aria.adobe.com/Link), and [testing](https://react-aria.adobe.com/testing).
- [Dependency consolidation in 1.17](https://react-aria.adobe.com/releases/v1-17-0) and [1.21 release](https://react-aria.adobe.com/releases/v1-21-0).
- [Tailwind Variants introduction](https://www.tailwind-variants.org/docs/introduction) and [composition](https://www.tailwind-variants.org/docs/composing-components).
- [Tailwind upgrade guide](https://tailwindcss.com/docs/upgrade-guide), also read from its [official source](https://github.com/tailwindlabs/tailwindcss.com/blob/main/src/docs/upgrade-guide.mdx).
- Published npm metadata: [RAC 1.21.1](https://registry.npmjs.org/react-aria-components/1.21.1), [React Aria 3.52.1](https://registry.npmjs.org/react-aria/3.52.1), [Stately 3.50.0](https://registry.npmjs.org/react-stately/3.50.0), [Tailwind 4.3.3](https://registry.npmjs.org/tailwindcss/4.3.3), [Tailwind Variants 3.3.1](https://registry.npmjs.org/tailwind-variants/3.3.1), [merge 3.7.0](https://registry.npmjs.org/tailwind-merge/3.7.0), and [RAC plugin 2.2.0](https://registry.npmjs.org/tailwindcss-react-aria-components/2.2.0). Published package READMEs were also inspected for merger compatibility.
