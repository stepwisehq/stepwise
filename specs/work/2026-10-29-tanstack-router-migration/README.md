# TanStack Router migration

## Status and scope

- Started: 2026-10-29.
- Status: Complete; integration and test-retention re-review implemented and validated on 2026-10-31.
- Goal: Replace React Router with TanStack Router while preserving existing URLs, navigation behavior, and type-safe routes.
- User constraint: Keep this narrowly focused on the migration. Ask before expanding scope. No additional layout, loading, or data-fetching architecture.
- Coordination: GPT-6.1 Sol agents handle research, implementation, validation, and independent reviews; the primary agent coordinates scope and acceptance.

## Plan

1. Inventory route definitions, navigation consumers, authentication return URLs, history behavior, and Storybook integration. Confirm the supported TanStack APIs and establish baseline checks.
2. Replace the router and migrate existing consumers using typed route definitions and parameters. Preserve current component/store ownership and URL behavior.
3. Add focused regression coverage for migration-sensitive behavior. Run UI tests, TypeScript/production build, and relevant Storybook/browser checks.
4. Obtain independent implementation and behavior/type-safety reviews. Address in-scope findings and record final validation and limitations.

## Acceptance

- React Router runtime imports and dependency are removed from the UI.
- Existing authentication, workspace, page, execution, and activity URLs remain usable.
- Route targets and parameters retain compile-time checking through TanStack Router.
- Existing navigation and authentication redirects preserve required search/hash/history behavior.
- Existing layouts, loading UI, stores, and fetching behavior remain owned where they are today.
- Tests and build pass, or any pre-existing/environmental blockers are documented precisely.

## Findings, validation, and reviews

### Research decisions

- Use a code-based TanStack Router tree, retaining the current flat route/component structure. No file-routing generator or new layouts/loaders are needed.
- Target exact `@tanstack/react-router` version `1.170.46`, confirmed against the npm registry and official documentation.
- Preserve the optional page URL, authentication query string values and full continuation URLs, existing root replacement redirect, and page/execution reload behavior on back/forward navigation.
- Use registered TanStack route typing for navigation targets and parameters. Replace the unused handwritten parameter extraction rather than retaining two competing type systems.
- Migrate existing React Aria link and Storybook router integrations as required to remove React Router.
- Research completed independently by GPT-6.1 Sol agents covering repository behavior and official TanStack APIs.

### Baseline

- `pnpm install --frozen-lockfile`: passed; no tracked dependency changes.
- `pnpm --dir ui test:run`: 14 files passed; 107 tests passed, 1 skipped.
- `pnpm --dir ui build`: passed, including TypeScript compilation.
- Existing build warnings: large JavaScript chunk and Tailwind sourcemap warning.

### Migration validation and independent reviews

- Implementation uses a registered code-based route tree, native typed navigation, and `createLink` for the existing React Aria link component. Store injection and current Wrapper effects remain in place.
- React Router production and story imports are removed. The dependency/lock diff contains only replacement routing packages and their transitive dependencies.
- A URLSearchParams-compatible search codec preserves authentication string values and repeated query keys. TanStack's default JSON search codec changed these values; independent review reproduced the difference and the implementation corrected it.
- TypeScript/production build and Storybook build passed after migration. Existing bundle/sourcemap warnings remain.
- Ten production-router test cases cover route ranking, encoded parameters, authentication queries and continuation URLs, unknown routes, and history push/replace/back/forward behavior. Compile-time negative cases reject unknown targets, missing execution parameters, and numeric path parameters.
- Independent behavior review: no remaining actionable findings after the query codec correction; unknown paths render native not-found output without mounting Wrapper.
- Independent type/scope review: no actionable findings in route registration, navigation/link inference, module cycles, story providers, or dependency scope.
- Browser validation uses this worktree's isolated Aspire instance. Optional semantic embeddings prevented initial startup; restarting with runtime argument `--Search:SemanticEnabled=false` made server/UI healthy without configuration changes.

### Initial migration checks — 2026-10-30

- `pnpm install --frozen-lockfile`: passed with the new dependency graph.
- `pnpm --dir ui test:run`: 15 files passed; 117 tests passed, 1 skipped.
- `pnpm --dir ui build`: passed, including route type checks.
- `pnpm --dir ui build-storybook --disable-telemetry`: passed. Existing sourcemap/docgen/chunk warnings remain.
- E2E lint/typecheck: passed; 8 existing lint warnings.
- Three new Chromium routing tests pass: signed-out deep-link login preserves query/hash; Back reloads the same active page and Forward returns to the workspace; document creation from an already-open page selects the new document and its editable content.
- The signed-out test exposed a transition lifecycle difference: the outgoing Wrapper sees the login location before unmounting. The existing execution journey also failed during document initialization. A detached original-frontend checkout at `d2ad032` passed that exact journey with identical backend source, test/configuration, Prose bundle, and runtime settings, confirming a migration regression.
- Root cause: TanStack publishes the new location while the old route parameters are still committed. Existing effects could redirect the outgoing auth route again or reload the old page over a newly created document. The initial correction gated routing effects on native router idle status and tracked the last processed history entry to prevent same-URL execution restoration loops. The re-review below replaces that tracking workaround with explicit navigation ownership and uses match-scoped reads where appropriate.
- Initial existing browser subset: 8 passed, 1 skipped, 2 failed. The migration regression was corrected. The final four-case browser run passes (14.7 seconds): all three focused routing tests plus the complete document/publication/execution journey, extended with execution Back reload (GET 200) and Forward navigation to the page. Final UI tests and production build also passed after the last correction.
- The admin filtering test fails identically against the original frontend at `d2ad032`, confirming that failure predates this migration. No admin code was changed.
- Both owned migration and baseline Aspire instances were stopped; `aspire ps` returned `[]`. The temporary detached baseline worktree was removed. `git diff --check` passed. No commit, push, or PR was created.
- Asynchronous root redirect cancellation remains source-reviewed rather than browser-tested. Page and execution POP are covered by browser checks. Chromium was used; Firefox and WebKit were not exercised.

The migration adds no layout, loading UI, loader, data-fetching architecture, or unrelated feature changes. See [retro.md](./retro.md) for lessons.

## Integration re-review — 2026-10-31

The user requested a second review for the cleanest integration after discussing [TanStack Router issue #3110](https://github.com/TanStack/router/issues/3110), which distinguishes requested location from rendered route matches. GPT-6.1 Sol agents independently reviewed the installed APIs, implementation, and test-retention decisions.

Completed corrections remain within the migration:

- Wrapper reads rendered route identity/pathname with `useMatch` and parameters with native match-scoped `useParams`. Route definitions now pass Wrapper directly; route-path props and per-route wrapper functions are removed. Layout/render logic no longer reads the global location or waits on pending state.
- All authentication screens read validated, typed search through route-scoped `useSearch`, replacing global URL reparsing. Safe continuation handling accepts undefined search values as absent.
- `setActiveRunbookExecution` restores state without navigation. Explicit `openRunbookExecution` owns navigation for both execution creation and activity-list selection. This removes the same-URL feedback loop and the processed-location ref entirely.
- Only effects using full auth continuation URLs, history-entry identity, and root departure cancellation retain pending-state guards. Match objects do not contain raw hash/history identity or action, so these global reads still require committed-state alignment. The small history-action adapter preserves Back/Forward reload behavior without introducing another synchronization architecture.
- The route tree has no JSX after removing the wrapper functions, so it remains in `routes.ts`.

### Test-retention decisions

- Keep permanent route ranking/optional/encoded-parameter tests, query/token/continuation tests, compile-time invalid-navigation cases, and the custom history-action classifier test. These assert application contracts or app-owned compatibility behavior.
- Keep all three targeted browser regressions and the execution Back/Forward extension. They caught real login, document creation, and execution-restoration defects that router-only tests could not detect.
- Update the store test to verify restoration never navigates; add an explicit user-open test that activates the execution and navigates exactly once. Cover absent typed auth search as undefined in the existing continuation helper tests.
- Remove the private `_notFound` assertion, which only checked TanStack's default behavior. Remove generic history-length assertions; the remaining classifier test targets this application's adapter. No temporary migration-comparison tests or baseline checkout are carried forward.

### Re-review validation and independent review

- UI tests: **118 passed, 1 skipped**, across 15 files.
- Production TypeScript/Vite build: passed; existing large-chunk/Tailwind sourcemap warnings remain.
- Final four-case Chromium run: **4 passed** in 15.9 seconds, including the full publication/execution journey, activity selection, execution Back/Forward, auth continuation, page POP, and document creation from an open page.
- Storybook production build: passed; existing docgen/chunk warnings remain.
- E2E lint/typecheck: passed with existing warnings. `git diff --check`: passed.
- Independent behavior reviewer and independent type/cleanliness reviewer found no actionable issues in the final simplified code. The behavior reviewer also ran 38 focused tests independently.
- The owned isolated Aspire stack was stopped and `aspire ps` returned `[]`. No baseline checkout was created for the re-review. Dependencies were unchanged during this pass; the prior frozen-install validation still applies.
- Root asynchronous cancellation remains source-reviewed, and Firefox/WebKit were not run. The admin filtering failure was already reproduced on the original frontend and remains out of scope.
- No commit, push, or PR was created.
