# UI npm security upgrades

Status: Complete

Started: 2026-09-29

## Objective and decisions

Address known security advisories through targeted upgrades of direct UI dependencies. Prefer patched releases within the current major; use major upgrades where fixes require them. Let pnpm resolve the selected packages' dependencies normally, without forcing individual transitive versions.

The user explicitly excluded the prose project. This plan supersedes the initial proposal that included its Rollup upgrade.

### Included

- The seven UI dependency upgrades listed below, removal of the direct internal router dependency, and necessary compatibility/type changes.
- Focused regression checks for affected application behavior.
- Before/after audit evidence and a short accounting of remaining UI findings.
- Updates to this work record during implementation; capture lessons and suggested follow-ups in a sibling `retro.md` at completion.

### Excluded

- Prose dependencies, its Rollup upgrade, its source/configuration, and dedicated prose build/runtime validation.
- Unrelated dependency refreshes, React modernization, package-manager migration, and new security automation or CI audit gates.
- Blanket `audit fix`, transitive overrides, manual lockfile security patches, or new patches to third-party packages.
- RJSF, Tiptap/ProseMirror, SignalR/Azure, and lint-tooling migrations in this pass. Record remaining findings under those direct parents for separate follow-up.
- Publishing, deployment, and unrelated application refactors.

Zero total audit findings is not an acceptance criterion.

## Research baseline

Read-only research on 2026-09-29 inspected package manifests, the root lockfile, npm registry metadata, audit advisories, source usage, build configuration, and prior upgrade validation.

The root workspace audit reported 79 findings: 1 critical, 32 high, 40 moderate, and 6 low. **This is a workspace-wide historical baseline, including prose and transitive dependencies, not a UI-only count or a count of confirmed application exploits.** The audit's development/runtime categorization was not useful for this workspace; classify exposure using manifest ownership and actual source usage.

The root lockfile governs the UI workspace. The server npm manifest contains scripts but no dependencies. The existing Node 24/pnpm 8.15.4 toolchain and recently upgraded Vite/Storybook stack can remain in place.

No installs, builds, browser checks, or implementation tests were performed during planning. The working tree was clean before this plan was written.

## Dependency results

These versions were checked against registry metadata during planning. Recheck release notes, package metadata, and current advisories when implementation begins. Prefer these release lines unless a newer security fix or concrete compatibility requirement warrants changing them; record any adjustment and its reason.

The planned targets remained current after checking npm metadata, the live audit, the React Router v7 changelog/advisories, and the ECharts v6 upgrade guide/advisory on 2026-09-29.

| Direct UI dependency | Locked baseline | Planned target | Actual resolved | Purpose |
| --- | --- | --- | --- | --- |
| `dompurify` | 3.0.5 | 3.4.16 | 3.4.16 | Sanitization security fixes within major 3 |
| `jsonpath-plus` | 7.2.0 | 10.4.0 | 10.4.0 | Patched evaluation vulnerabilities without taking an unrelated major 11 upgrade |
| `lodash-es` | 4.17.21 | 4.18.1 | 4.18.1 | Security fixes within major 4 |
| `nanoid` | 4.0.2 | 5.1.16 | 5.1.16 | Patched ID generation vulnerabilities |
| `uuid` | 9.0.0 | 11.1.1 | 11.1.1 | Patched buffer-handling advisory |
| `react-router-dom` | 6.11.1 | 7.18.4 | 7.18.4 | Navigation fixes unavailable on the checked Router 6 line |
| `echarts` | 5.4.3 | 6.1.0 | 6.1.0 | Lines-series tooltip XSS fix |
| `@remix-run/router` | 1.6.1 | Remove direct dependency | Removed | Replaced internal imports with public Router 7 APIs/types |

`@types/dompurify` and `@types/uuid` were also removed because the upgraded packages provide their own declarations.

Preserve existing manifest version-range conventions where practical, raise the declared version floor to the selected release, and verify the concrete resolved versions in the lockfile. Remove `@types/dompurify` and `@types/uuid` when the upgraded packages' bundled declarations replace them successfully.

## Application-specific constraints

- **Search sanitization:** `RunbookSearchComboBox` sanitizes string previews with `ALLOWED_TAGS: ['b']` before passing them to `html-react-parser`. Preserve that ordering and highlighting. DOMPurify is an actual rendering security boundary. An advisory concerning hostile live nodes with `IN_PLACE` is not evidence of exposure in this string-input path.
- **JSONPath:** `swErrorToExtraErrors` uses `JSONPath.toPathArray(err.property)` to map server validation errors to form fields. No JSONPath query/filter evaluation was found. Upgrade the dependency, but do not describe evaluator code execution as a demonstrated application exploit or add a custom JSONPath implementation.
- **IDs and Lodash:** Nano ID generates upload filename prefixes with the default size; UUID usage found was `v4`. The reported UUID buffer issue concerns other methods. Preserve IDs and upload behavior. Lodash cloning/merging supports workflow definitions and schema forms.
- **Routing:** The UI uses `createBrowserRouter` with client-side element routes. `AppStore` imports the internal `Router` type and `Wrapper` imports runtime `Action` from `@remix-run/router`. Replace those with appropriate public API types/navigation values. Keep React 18 and the existing route architecture. Login/auth flows consume return-path query parameters and need specific regression checks.
- **Charts:** Existing chart definitions include bar, scatter, heatmap, and boxplot uses; research did not establish reachability of the vulnerable Lines-series configuration. Still upgrade the direct dependency and verify populated charts, including the data-tool import and custom tooltip behavior.
- **Deferred packages:** RJSF has a custom patch for embedded `ui:*` schema annotations; preserve it. Tiptap, direct ProseMirror imports, and the collaboration package are coupled to persisted documents and the server. Do not pull those migrations into this pass to improve the audit count.

## Phases and dependencies

### 1. Establish the UI baseline

Status: Complete

1. Read repository instructions and inspect the current working tree. Preserve unrelated changes.
2. Confirm Node and pnpm versions; use pnpm for package management.
3. Capture resolved direct UI versions and run `pnpm audit --json` from the workspace root. Attribute findings to UI dependency paths and separate prose-only paths in the report; do not assume changing the current directory automatically restricts the audit to UI.
4. Install with the existing frozen lockfile and run the UI tests and production builds listed below. Record pre-existing failures before changing dependencies.
5. Revalidate the proposed targets and inspect migration notes for the necessary major upgrades.

### 2. Upgrade smaller runtime dependencies

Status: Complete

1. Upgrade DOMPurify, JSONPath Plus, Lodash ES, Nano ID, and UUID through targeted pnpm operations against the UI package.
2. Make only required compatibility/type changes, including removing redundant type packages.
3. Add focused behavior coverage for search sanitization and nested/array validation-error paths. Use nearby test/story patterns and real browser checks for DOM behavior; avoid introducing a broad new test stack.
4. Run relevant UI checks and inspect the dependency diff before proceeding.

### 3. Upgrade routing

Status: Complete

1. Upgrade React Router DOM to the verified patched 7.x target.
2. Replace internal router imports in `AppStore` and `Wrapper`, then remove the direct `@remix-run/router` dependency.
3. Apply only necessary Router 7 migration changes. Preserve client-side routing and React 18.
4. Verify deep links, login/auth return paths, query parameters, back/forward navigation, and malformed or external-looking return values, including the advisory's backslash cases. Check same-origin return behavior; the package upgrade alone is not proof that application return-URL handling is correct.

### 4. Upgrade charts

Status: Complete

1. Upgrade ECharts to the verified patched 6.x target.
2. Address required API/type changes locally in chart integration and fixtures.
3. Check populated bar/scatter/heatmap/boxplot views, tooltips, dark/light themes, and resizing. Use representative data rather than accepting empty charts as sufficient verification.

Phases 2–4 have independent behavior checks after the baseline, but execute manifest and lockfile mutations sequentially. They all modify the same package and root lockfile. A simple sequential implementation is appropriate.

### 5. Validate, review, and document residual findings

Status: Complete

1. Run the complete UI validation set and focused browser checks.
2. Repeat the audit and confirm the targeted vulnerable direct versions and router path are resolved. Check actual installed/locked versions; manifest edits alone are insufficient.
3. Record remaining UI findings by owning direct dependency, with advisory, exposure evidence, and proposed follow-up. Do not label a finding unreachable without evidence or suppress findings to make the output green.
4. Review the shared lockfile for unnecessary churn and verify no intentional changes to prose's importer/dependency resolutions. Shared package entries may change naturally; inspect and explain any effect rather than hand-editing the lockfile.
5. Update this README with actual versions, phase status, checks, limitations, and review results. Create `retro.md` for lessons and suggested follow-ups. Mark complete only when the acceptance criteria are met.

## Implementation results

Implementation completed on 2026-09-29 with Node 24.21.0 and pnpm 8.15.4. The seven selected direct dependencies resolve to the versions in the dependency table above. The direct internal Router package and the two obsolete type packages are absent from both the UI manifest and installed dependency graph.

Compatibility work was limited to the affected UI behavior:

- Router types and navigation values now come from the public `react-router-dom` API. Auth redirects use one same-origin return-path parser, preserve path, query, and hash, and reject absolute, protocol-relative, and backslash-based inputs.
- Schema-form tests cover simple, nested, array-indexed, and repeated server validation errors after the JSONPath upgrade.
- Storybook gained deterministic hostile-search, populated-chart, and editor-upload fixtures. These exercise the production integrations without relying on seeded application data.
- ECharts 6 required no production chart API changes. Representative chart stories were populated so tooltip, theme, and resize behavior could be checked rather than inferred from empty canvases.

The shared lockfile changed only through targeted pnpm operations. The prose importer is unchanged. Shared package entries changed where normal resolution or deduplication required it, including RJSF paths resolving the selected `lodash-es` and patched Nano ID 3.x releases, plus the selected packages' own dependency graph changes. No override, blanket audit fix, or hand-edited lockfile entry was used.

### Validation

| Check | Result |
| --- | --- |
| Baseline `pnpm install --frozen-lockfile` | Passed |
| Baseline `pnpm --dir ui test:run` | Passed: 6 files, 14 tests |
| Baseline `pnpm --dir ui build` | Passed with the existing source-map and chunk-size warnings |
| Baseline `pnpm --dir ui build-storybook --disable-telemetry` | Passed with the existing chunk-size warning |
| Final `pnpm install --frozen-lockfile` | Passed |
| Final `pnpm --dir ui test:run` | Passed: 8 files, 25 tests |
| Final `pnpm --dir ui build` | Passed with the same source-map and chunk-size warnings |
| Final `pnpm --dir ui build-storybook --disable-telemetry` | Passed with the same chunk-size warning |
| Storybook `play` interactions | Passed: AlertDialog trigger actions, Button render-prop composition, and Panel resizing all finished without browser or Storybook errors |
| Final `git diff --check` | Passed |
| Audit | Improved from 79 findings (1 critical, 32 high, 40 moderate, 6 low) to 38 (0 critical, 21 high, 15 moderate, 2 low) |

The final audit still exits nonzero because of the documented deferred groups below. None of its advisory paths contain the upgraded vulnerable versions of DOMPurify, JSONPath Plus, Lodash ES, Nano ID, UUID, React Router, `@remix-run/router`, or ECharts.

Focused browser checks ran against the isolated Aspire UI and Storybook resources:

- Search previews retained `<b>` highlighting while stripping an image event handler, script element, and JavaScript URL. No hostile marker executed.
- Login redirected an unauthenticated `/1/1?tab=history#step-2` request through an encoded `returnUrl`, then returned to the complete path. Back and forward navigation preserved the expected URLs. Absolute, protocol-relative, and forward/backslash variants stayed on the UI origin.
- Populated bar, scatter, heatmap, and boxplot charts rendered data and useful tooltips. Canvas dimensions reacted to viewport resizing, and ECharts initialized with the expected dark and light theme state.
- Pasting a PNG into the editor issued the attachment request with an `image/png` body and a 21-character Nano ID filename prefix, then inserted the successful response as an image node.

### Remaining audit findings

Every remaining advisory has at least one UI dependency path. Some tooling advisories also have prose paths, but there are no prose-only advisories in the final workspace result. These findings remain grouped under their owning direct UI dependency rather than being forced away with transitive overrides.

| Owning direct dependency | Remaining advisories | Exposure and follow-up |
| --- | --- | --- |
| `@microsoft/signalr` 7.0.2 | `tough-cookie` GHSA-72xf-g2v4-qvf3; `ws` GHSA-3h5v-q93c-6h6q and GHSA-96hv-2xvq-fx4p | Runtime connection path. Refresh SignalR with the related Azure/client work. |
| Azure core client/rest pipeline 1.7.x | `@tootallnate/once` GHSA-vpq2-c234-7xj6 | Generated-client runtime path. Handle with an Azure generated-client migration. |
| RJSF 5.17.1 | `ajv` GHSA-2g4f-4pwh-qvx6; Lodash GHSA-r5fr-rjxr-66jc, GHSA-f23m-r3pf-42rh, and GHSA-xxjr-mmjv-4gpg | Schema-form runtime path. The vulnerable API is not established as reachable; migrate the RJSF family together and preserve its local patch. |
| Tiptap 2.2.0-rc.3 family | `markdown-it` GHSA-38c4-r59v-3vqw, GHSA-6v5v-wf23-fmfq, and GHSA-253c-mchw-3w2r; `linkify-it` GHSA-22p9-wv53-3rq4 and GHSA-v245-v573-v5vm | Editor and persisted-document runtime path. Migrate Tiptap, ProseMirror, collaboration, and document compatibility together. |
| Storybook 10.6.0 and React Spectrum overlay tooling | Rollup GHSA-gcx4-mw62-g8wm and GHSA-mw96-cpmx-2vgc; esbuild GHSA-67mh-4wv8-2f99; Babel runtime GHSA-968p-4wvh-cqc8; picomatch GHSA-3v7f-55p6-f55p and GHSA-c2c7-rcm5-vvqj | Local build and Storybook paths; some are shared with prose. Recheck when compatible patched releases are available. |
| ESLint and TypeScript ESLint toolchain | GHSA-grv7-fg5c-xmjg, GHSA-952p-6rrq-rcjv, GHSA-3xgq-45jj-v275, GHSA-v6h2-p8h4-qcjw, GHSA-mh29-5h37-fv8m, GHSA-3ppc-4f35-3m26, GHSA-7r86-cg39-jmmj, GHSA-23c5-xmqv-rm74, GHSA-2g4f-4pwh-qvx6, GHSA-25h7-pfq9-p65f, GHSA-rf6f-7fwh-wjgh, GHSA-f886-m6hf-6m8v, GHSA-3v7f-55p6-f55p, GHSA-c2c7-rcm5-vvqj, GHSA-h67p-54hq-rp68, GHSA-3jxr-9vmj-r5cp, GHSA-52cp-r559-cp3m, GHSA-mh99-v99m-4gvg, GHSA-rgw5-rvv9-x895, GHSA-5p4m-2wfm-xmqj, GHSA-2883-xcg3-v3hh | Development tooling paths. Upgrade ESLint and TypeScript ESLint as a separate toolchain change. |

### Limitations

The isolated application database contained no representative organization, workspace, runbook, or document. The deep-link routing behavior was verified, but loading the arbitrary post-login entity produced the expected generated-client not-found error. The existing-document open/edit/save/reload smoke check could not be performed.

The editor upload check used Storybook with a mocked successful attachment response, so it verified Nano ID filename generation, request construction, and editor insertion without exercising storage through the real server endpoint. A persisted-data environment remains necessary for the full document smoke check.

## Relevant files and reference points

Paths below are relative to this work record and resolve to the current checkout.

| File | Planned change or reference |
| --- | --- |
| [ui/package.json](../../../ui/package.json) | Targeted upgrades and removal of obsolete direct/type dependencies |
| [pnpm-lock.yaml](../../../pnpm-lock.yaml) | Regenerate normally through pnpm; inspect scope |
| [RunbookSearch.tsx](../../../ui/src/components/widgets/RunbookSearch/RunbookSearch.tsx) | `RunbookSearchComboBox`: sanitization and highlighting |
| [RunbookSearch.stories.tsx](../../../ui/src/components/widgets/RunbookSearch/RunbookSearch.stories.tsx) | Existing search fixtures for browser regression coverage |
| [SchemaForm.tsx](../../../ui/src/components/SchemaForm/SchemaForm.tsx) | `swErrorToExtraErrors`: property-path conversion |
| [SchemaForm.stories.tsx](../../../ui/src/components/SchemaForm/SchemaForm.stories.tsx) | Form validation and rendering fixtures |
| [WorkflowDefinition.spec.ts](../../../ui/src/stores/WorkflowDefinition.spec.ts) | Existing workflow behavior coverage relevant to cloning/merging and IDs |
| [AppStore.ts](../../../ui/src/stores/AppStore.ts) | Replace internal `Router` type dependency |
| [Wrapper.tsx](../../../ui/src/screens/Wrapper.tsx) | Replace internal navigation `Action` dependency |
| [main.tsx](../../../ui/src/main.tsx) | Existing `createBrowserRouter` composition; preserve architecture |
| [Login.tsx](../../../ui/src/screens/Login.tsx) | Return-path navigation verification |
| [EChart.tsx](../../../ui/src/components/EChart/EChart.tsx) | ECharts initialization, updates, theme, and disposal |
| [workflow charts](../../../ui/src/components/widgets/charts/workflow) | Populated chart regression checks and compatibility changes if needed |
| [Editor/hooks.ts](../../../ui/src/widgets/Editor/hooks.ts) | Upload filename generation with Nano ID; smoke-test uploads |
| [RJSF patch](../../../patches/@rjsf__core@5.17.1.patch) | Existing behavior to preserve; no RJSF migration in this pass |
| [Vite upgrade work record](../2026-09-22-vite-upgrade/README.md) | Prior build/browser evidence and documented Storybook fixture failures |

Add any new focused tests alongside their owning UI code following the existing `.spec.ts` conventions. The existing schema utility test and HubClient test contain placeholder assertions; do not treat them as meaningful coverage for unrelated behaviors.

## Verification and acceptance

Run from the repository root:

1. `pnpm install --frozen-lockfile`
2. `pnpm --dir ui test:run`
3. `pnpm --dir ui build`
4. `pnpm --dir ui build-storybook --disable-telemetry`
5. `pnpm audit --json` — compare UI findings with the baseline; a nonzero exit from documented residual findings does not automatically fail this scoped pass.
6. `git diff --check`

Focused browser verification:

- Normal search highlighting still renders; scripts, event handlers, and hostile markup in search previews cannot execute.
- Validation errors land on the correct simple, nested, and array-index fields.
- Deep links and login/auth return paths work; browser back/forward preserves the expected view; malformed return paths do not produce unexpected external navigation.
- Representative populated charts retain useful tooltips, layout, themes, and resizing.
- Image upload filenames and successful upload behavior remain intact.
- Existing documents can be opened, edited, saved, and reloaded through the UI as a general smoke check; this does not introduce dedicated prose-project validation.

Use the existing app/Storybook startup workflow and repository Aspire guidance if a local app is needed. Baseline and distinguish existing story failures from upgrade regressions; do not expand this task into repairing unrelated fixtures. Dedicated .NET/prose tests and server publishing are outside this UI dependency pass.

Completion requires the selected direct dependencies to resolve to verified patched releases, relevant checks to pass without new regressions, and remaining findings/limitations to be documented. Record unavailable verification honestly rather than claiming success.

## Advisory references

- [JSONPath Plus evaluation vulnerability](https://github.com/advisories/GHSA-hw8r-x6gr-5gjp) — fixed in 10.3.0 or later at research time; current use is path parsing.
- [React Router navigation bypass](https://github.com/advisories/GHSA-wrjc-x8rr-h8h6) — the checked Router 6 line remains affected; fixed in 7.18.0 or later.
- [ECharts Lines tooltip XSS](https://github.com/advisories/GHSA-fgmj-fm8m-jvvx) — fixed in 6.1.0.
- [UUID buffer bounds issue](https://github.com/advisories/GHSA-w5hq-g745-h8pq) — distinguishes affected methods from the application's `v4` calls.
- [Nano ID integer overflow](https://github.com/advisories/GHSA-xwg4-73v4-xw9w) — one of several advisories considered when choosing the patched 5.x target.

## Implementation handoff

Implement this plan rather than producing another planning-only response. Recheck the current checkout and advisories, then complete phases 1–5 within the UI-only scope. Use pnpm, preserve unrelated work, and keep direct dependency updates reviewable. Do not upgrade prose, introduce transitive overrides, run blanket audit fixes, or expand into deferred package migrations. Update this record with actual changes, validation, residual findings, and limitations; record lessons in `retro.md`. Finish with a concise summary of the upgrades, verification, and any remaining risks. Do not publish or deploy.
