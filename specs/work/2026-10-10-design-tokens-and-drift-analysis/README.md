# Design tokens and drift analysis

Status: Complete. Started 2026-10-10. Changes are uncommitted.

## Scope and design direction

Investigated design drift following React Aria modernization, consolidated shared design decisions into a CSS-first Tailwind v4 theme, and migrated shared controls and feature consumers. Adobe Spectrum supplies the token organization; StepWise retains its compact scale, visual identity, and approved page-list styling.

The user requested GPT-6.1 Sol delegation and involvement in executive decisions. Sol agents performed investigation, implementation, independent cross-review, and browser validation; the coordinating agent handled integration and page-list verification. After the VM crash, workspace edits were verified intact and the user asked to drive the work to completion. The resumed implementation followed the stated recommendation: preserve StepWise's appearance, make targeted contrast corrections, and bring broader design changes back to the user.

## Research and drift findings

Tailwind 4.3.3 was already installed. The previous theme combined eight semantic colors, a legacy JavaScript config, and component-owned palette/dark rules. Initial source inventory excluding stories, tests, and generated clients found 351 direct palette utility occurrences across 56 files and 72 dark variants across 20 files; these were regex counts, not parsed declarations.

| Finding | Evidence and disposition |
| --- | --- |
| Read-only field cue removed during modernization | The former Input stylesheet distinguished read-only inputs; migrated field recipes did not. Restored a muted cue while retaining keyboard focus and selection. Covered by the Input States interaction story. |
| Undefined Spectrum/sample variables | Checkbox/radio invalid/focus rules, Table, and activity-list styling referenced variables without normal-theme definitions. This debt predates modernization. Replaced with actual product tokens and corrected invalid selectors. |
| Inconsistent overlay and interaction colors | Menu, tooltip, switch, and collection styles mixed sample colors, missing foregrounds, and incomplete dark rules. They now consume semantic roles and explicit foreground/background pairs. |
| Duplicated or ineffective tab rules | Removed dead main stylesheet selectors and consolidated effective state styling in the Tabs component. Compact tabs retain neutral selection and pink hover/marker decisions. |
| Forced-colors alias mismatch | Tailwind inline aliases bypass overrides to only the public color variable. Custom indicators use system colors, and ordinary nested buttons let the browser adjust colors. Scoped collection sample selectors to their owning collection. |
| Dark field palette differs from pre-migration code | Source-proven change, but not established unwanted drift. Retained the current semantic field palette. |
| Page-list fixture no longer rendered pages | Later workspace filtering required an active workspace. Set workspace 1 in the fixture only; production behavior is unchanged. |

The prior page-switch white-line report and interactive native-pointer Escape limitation remain unproven; no speculative behavior changes were introduced.

## Implementation

- [theme.css](../../../ui/src/theme.css) owns semantic light/dark colors, the exact compact typography scale, shared radii, shadows, and repeated motion timings. Tailwind palette/scales remain primitives; component-specific roles preserve intentional tree, logo, auth, editor, and workflow-category distinctions.
- [main.css](../../../ui/src/main.css) now uses CSS-first Tailwind plugins, a class-driven dark variant, documentation typography, and search pseudo-element resets. Removed the legacy JavaScript config. Compact font sizes still inherit line-height rather than acquiring Tailwind's default per-size line heights.
- Shared controls, auth/shell screens, editor surfaces, assistant, metrics, and activity widgets use semantic roles. Component-owned layout geometry stays local. Third-party chart/editor themes and embedded brand artwork retain their own color systems.
- Filled actions/statuses use explicit fill/on-color pairs; foreground accent colors can adapt independently in dark mode. Positive light text and filled success/CTA backgrounds use green700: white text contrast is approximately 4.94:1 versus 3.22:1 on green600. Warning text is separate from the amber-filled status role. These are intentional readability corrections.
- Preserved button minimum heights of 24/32/40px, exact assistant typography, original logo theme swaps/static brand color, and approved tree colors and geometry. Overlay shadows/timings were tokenized without changing values.
- Added field/checkbox/radio state fixtures and a production-equivalent progress fixture. Field interaction assertions cover read-only editing prevention, focusability, disabled tab skipping, and invalid semantics.
- [UI guidance](../../../ui/README.md#design-tokens) documents consumption, foreground/fill pairs, local geometry, and forced-colors behavior. [Retrospective](./retro.md) records the main lessons.

## Actual validation

Final checks ran with Node 24.21.0, pnpm 8.15.4, and installed Playwright Chromium. Dependencies and lockfile were unchanged.

| Check | Result |
| --- | --- |
| UI unit suite | 14 files passed; 107 tests passed, one existing skip. |
| Production build | Passed after all code changes, including TypeScript. Existing large-chunk and Tailwind sourcemap warnings remain. |
| Storybook build | Passed after all code changes. Existing documentation/docgen and bundle warnings remain. |
| Existing schema-form browser suite | 8/8 passed: arrays, dirty/save/reset, validation, read-only/defaults, method/capture flags, input settings, and secret textarea. |
| Shared controls, light/dark | 26 final-build browser checks passed with zero page errors: read-only/disabled/invalid fields, button sizing, focus rings, menus, tooltip arrows, progress and representative feature fixtures. Additional invalid checkbox/radio checks confirmed actual borders and selected fills. |
| Forced colors | Checkbox/radio system outlines, progress gradient removal/system styling, and nested GridList buttons' browser-owned system colors passed. Table's analogous button override was source-reviewed. |
| Overlay token preservation | Tooltip: original shadow, 4px radius, 200ms entry. Popover: original composite shadow, 6px radius, 70ms entry. Checked in both themes. |
| Assistant/editor/activity | Assistant interaction finished with cleared composer, disabled Send, and welcome state; fixtures rendered without page errors. Browser probes confirmed prose link/code/marker mode values and code radius; activity list used system colors in forced-colors mode. |
| Page-list interaction stories | Default, DelayedHierarchy, DeepLinkedPage, and NewBranch all emitted Storybook success in both themes, eight successful play executions. |
| Page-list geometry and states | 42px rows and 24px nesting increments; approved hover/pressed/selected colors, selection precedence, border, marker, shadow, and inherited icon colors passed. Narrow long titles truncate. Keyboard collapse/expand and system focus outline passed. |
| Keyboard drag feedback | Purple insertion indicator remained zero-height; keyboard drag initiation and Escape cancellation passed in both themes. |
| Logo utility probes | Exact original light/dark black-white swaps and static indigo600 brand fill passed. |
| Independent review / diff | Sol cross-review findings resolved; final source review found no remaining material issues. `git diff --check` passed. |

Browser scripts and measurement output were temporary validation aids, not new test infrastructure. Persistent coverage lives in the existing tests and stories.

## Validation limits

No full backend application smoke was run for this frontend styling change. Native pointer-drag Escape was not revalidated; the earlier work record's interactive caveat remains. Destructive menu styling was checked by applying its production-used state attribute to a real rendered menu item. Logo utilities and prose properties included supplemental DOM probes. These are stylesheet checks, not claims of full application interaction coverage.

## References

- [Spectrum design tokens](https://spectrum.adobe.com/page/design-tokens): primitive, semantic, and component tiers; naming by intent/property/state.
- [Spectrum color](https://spectrum.adobe.com/page/color): background hierarchy and foreground/background pairing.
- [Spectrum design data](https://github.com/adobe/spectrum-design-data): reference organization, without importing Adobe's product palette.
- [Tailwind theme variables](https://tailwindcss.com/docs/theme) and [dark mode](https://tailwindcss.com/docs/dark-mode): CSS-first theme namespaces, inline aliases, and class-driven mode values.
