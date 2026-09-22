# Vite 8 upgrade

Status: Complete

## Scope and phases

1. Establish the Vite 4 baseline and check plugin compatibility — complete.
2. Update Vite and the supporting compiler, test runner, Storybook, and Node configuration — complete.
3. Validate production builds, tests, and development browser behavior — complete.

## Implementation

- Vite 4.4.9 → 8.3.0, React SWC plugin 3.3.2 → 4.3.3, Vitest 1.3.1 → 5.0.1, and Storybook 7.0.9 → 10.6.0.
- TypeScript 5.2.2 → 5.9.3, Node 24 types, and a Rolldown-compatible bundle visualizer. CI uses Node 24 and the repository's pnpm 8.15.4 with a frozen lockfile; supported runtimes match Vitest: Node 22.12+, Node 24, or Node 26+.
- Replace the patched React plugin with its SWC configuration hook, preserving standard decorators for MobX in development, tests, and production. Remove the unused styled-components compiler plugin.
- Consolidate Vite configuration and preserve the existing manifest path and development proxies.
- Migrate Storybook hooks to `storybook/preview-api`, use the consolidated core features plus the docs addon, preserve TypeScript prop extraction, and remove the obsolete release-notes CLI flag. Remove the fixed CLI port so Aspire’s `SBCONFIG_PORT` takes effect; standalone Storybook still defaults to port 6006.
- Fix the three baseline TypeScript errors (textarea ref typing and JSX `class` attributes), plus stricter compiler checks for set iteration and duration fallback. Supply the Login story's required callback.

## Validation and review

Baseline: four tests and the Storybook production build passed. The UI production command failed with three existing TypeScript errors before the upgrade.

- `pnpm install --frozen-lockfile` passed.
- `pnpm --dir ui test:run` passed: five tests in four files, including a new MobX accessor reactivity regression test.
- `pnpm --dir ui build` passed, including TypeScript checking and production bundling with source maps and the original manifest location.
- `pnpm --dir ui build-storybook --disable-telemetry` passed, including Monaco worker bundles.
- `pnpm --dir ui exec storybook doctor --disable-telemetry` reported a healthy project.
- Started an isolated Aspire AppHost; server, Vite, and Storybook reached healthy state. Vite used Aspire's HTTPS configuration and Storybook used its assigned port.
- Headless Chromium loaded the app and signed in as Developer through the Vite proxy without JavaScript errors.
- Storybook retained 81 stories and 44 documentation entries. Button rendered; selecting Empire switched the Tabs panel; Monaco rendered without JavaScript errors.
- The Workflow Timing story authenticated and fetched timings through the API proxy with HTTP 200 responses. The isolated database had no timing records.
- The toggle story's migrated `useArgs` interaction changed `aria-pressed` to `true` in both the development server and the built static Storybook. Both runs created decorated MobX theme stores without JavaScript errors.
- Review checked Vite-related peer compatibility, standard-decorator settings, production SWC activation, Storybook migration and port precedence, and the dependency diff. `git diff --check` passed.

The Dialog Default story failed because its unchanged markup uses `Heading slot="heading"` while the unchanged React Aria component requires `slot="title"`. This is recorded as a follow-up rather than expanded into the upgrade. No claim is made that every story or end-to-end workflow was tested. Existing bundle-size and outdated Browserslist-data warnings remain.

See [retro.md](./retro.md) for lessons and follow-ups.

## Full Storybook browser review

Follow-up requested by the user: start Storybook and inspect its appearance and behavior.

- Opened all 81 story routes in Chromium and inspected screenshots of every preview. The initial pass found eight failing previews, including four module-load errors displayed by Storybook without a browser `pageerror` event.
- Fixed the upgrade-related Stacked Tabs failure by supplying an explicit `storybook/test` action spy for `onSelectionChange`. Clicking its third tab now selects and displays the expected panel. This leaves **74 rendering stories and seven failing story fixtures**.
- Inspected Button, Tabs, AriaTextField, SchemaForm, and Monaco documentation pages; no JavaScript errors were reported.
- Verified checkbox and switch changes by clicking their visible labels, selecting Mint, opening and dismissing the modal, opening and dismissing the menu, toggling a button through `useArgs`, and editing the schema form.
- Changed the Button variant through Storybook Controls; the preview switched to its red negative style. The toolbar theme button toggles directly between light and dark; both rendered correctly.
- Inspected SchemaForm, TagField, and Tabs at 390px width. Tags wrapped, tabs remained readable, and none produced horizontal page overflow.
- The workflow charts render axes/empty states and their API requests succeed; the isolated database has no sample timing data. This is not a populated-data visual check.

### Remaining findings

| Preview | Finding | Evidence |
| --- | --- | --- |
| Dialog / Default | `Heading slot="heading"` is invalid; React Aria requires `title`. | [Dialog story](../../../ui/src/components/Dialog/Dialog.stories.tsx) |
| EChart / Default | No chart options are supplied; ECharts throws `option is null/undefined`. | [EChart story](../../../ui/src/components/EChart/EChart.stories.tsx) |
| Workflow / StepListItem / Default | The rendered workflow entry needs workspace context which the story does not supply. | [StepListItem story](../../../ui/src/screens/shell/runbookContent/leftPanel/StepListItem.stories.tsx) |
| RunbookActivityList / Default; RunbookList / Default and Drag Preview Item; Designer / Default | `createMemoryRouter([])` throws before the stories can render. | [Activity story](../../../ui/src/components/widgets/RunbookActivityList/RunbookActivityList.stories.tsx), [Runbook stories](../../../ui/src/components/widgets/RunbookList/RunbookList.stories.tsx), [Designer story](../../../ui/src/widgets/Designer/Designer.stories.tsx) |
| AlertDialog / Default — fixed in follow-up | The `isOpen = false` default overrode trigger context. Removed the default and verified opening, closing, and focus restoration. | [AlertDialog component](../../../ui/src/components/AlertDialog/AlertDialog.tsx) |

The remaining fixture/component logic is unchanged by the upgrade. These findings were inspected but left outside the migration fix. Lower-priority console warnings include ActionButton forwarding non-DOM props and CountGroup missing React keys.

The UI and Storybook production builds and all five tests passed after the Stacked Tabs fix. Storybook was left running through the isolated Aspire AppHost at the user's request.

## AlertDialog repair

User-requested follow-up to the browser review:

- React Aria selects local modal state whenever `isOpen` or `defaultOpen` is supplied. Removing the wrapper's `isOpen = false` default lets `DialogTrigger` own uncontrolled open state. Explicit controlled state remains supported; `defaultOpen` is now forwarded to Modal instead of Dialog.
- Pass callback functions to React Aria's `chain`, so the action handlers close the dialog and invoke the selected callback once.
- Replace native browser alerts in the story with Storybook action spies. Add a dedicated Trigger Interactions story covering keyboard opening, both action callbacks, Escape dismissal, and focus restoration, while keeping the Default story available for manual use.
- The console warning concerned the deprecated `useThemeParameters` helper. Read the same parameters directly from Storybook's context; the warning is gone.

Validation: Playwright/Chromium confirmed real mouse opening, Cancel and OK closing, Escape dismissal, focus restoration, and the expected non-dismissal on outside clicks. Explicit `isOpen=false`, `isOpen=true`, and `defaultOpen=true` cases passed. The Storybook interaction panel reports PASS for the keyboard regression check, including callback counts. The UI production build, TypeScript check, and all five existing Vitest tests passed. The seven unrelated story rendering failures remain outside this repair.
