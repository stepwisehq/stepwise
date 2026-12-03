# Development hot reload and store identity

## Status and scope

- Started: 2026-12-02.
- Status: Complete; focused fix, independent review, tests/build, and browser validation finished. Mixed UI/store edits have the transient limitation recorded below.
- Goal: Prevent UI hot reload from replacing store classes while mounted providers still register the previous class identity.
- Keep routing behavior and the existing store architecture. Separate shared route constants from router construction and remove relevant runtime import cycles.
- Coordination: GPT-6.1 Sol agents own import/history research, implementation, and browser validation; the primary agent coordinates scope, review, and the work record.

## Evidence

The reported browser investigation confirmed that React context exists when `Must call use hook for AppStore in context` occurs. Lookup using the newly evaluated class fails while lookup using the original class succeeds. Refreshing recreates the registry and clears the error.

[PR #116](https://github.com/stepwisehq/stepwise/pull/116), commit `2ceec9b`, is the suspected trigger: the router migration introduced a runtime path from store imports through router construction and screen components back to stores. The registry's dependence on class identity predates the migration. Historical before/after browser reproduction has not been established.

## Plan and acceptance

1. Trace runtime dependencies and compare the migration with its parent.
2. Separate shared route data and any necessary history helpers from component-importing router construction. Keep type-only dependencies erased at runtime.
3. Exercise repeated UI edits in a browser; verify store edits update safely or cause a full reload.
4. Run routing tests and the production UI build, review the final change, and record results and limitations.

## Validation and review

### Research and implementation

- Git comparison with the parent of `2ceec9b` confirms the migration added runtime route imports in both `AppStore` and `WorkspaceCtx`. Before the migration, route constants/helpers did not import screens; router construction lived in the entry point.
- Shared `RoutePath` values now live in `routePaths.ts`. All runtime consumers import this leaf module; the router's registered type remains available through erased type-only imports.
- History tracking and classification now live in `historyNavigation.ts`, removing the `Wrapper` backedge into router construction. The same WeakMap and PUSH/REPLACE versus history navigation behavior are preserved.
- Apparent cycles through type-only uses of contexts and editor types are erased during transpilation. Pre-existing runtime cycles between `Workflow` and `WorkflowDefinition` through `WorkflowEvent`, and between step settings components through shared schema values, remain outside the reported screen-edit failure scope. Neither reaches AppStore or router construction.
- Route paths, search codecs, component selection, and store registration/ownership are unchanged.

### Checks

- `pnpm install --frozen-lockfile`: passed; lockfile unchanged.
- `pnpm --dir StepWise.UI test:run`: 15 files passed; 118 tests passed, 1 skipped. Includes existing routing and history behavior tests.
- `pnpm --dir StepWise.UI build`: passed, including TypeScript and Vite (9,497 transformed modules). Existing chunk-size and Tailwind sourcemap warnings remain.
- Independent GPT-6.1 Sol review: no actionable findings. Route values, options, order, history subscription timing, and history classification are unchanged. Compiler-emitted import analysis confirms the AppStore/router runtime cycle is removed.
- Browser validation uses isolated Vite at `127.0.0.1:45983` and headless Playwright Chromium on the actual `/1/1` workspace route with mocked auth/org/workspace/page API responses. No separate backend stack is started.
- Six UI edits (two each to `Wrapper`, `Shell`, and `MainContent`) hot-reloaded with no page errors and an unchanged window token. Rendered shell widths and child DOM attributes confirmed the updates. The scratch script's `classMatches` check uses the mounted instance's constructor; it does not independently compare that constructor with the current module export.
- Two `AppStore` edits each changed the window token through a full document reload and exposed the updated instance marker. Both recovered the workspace without page errors or manual refresh.
- Sequential restoration of the temporary edits passed with no page errors. All transient source edits were restored and the owned Vite server stopped.
- Final `git diff --check`: passed. No commit or push performed.

### Additional independent reviews — 2026-12-02

Two GPT-6.1 Sol agents who did not implement the change independently reviewed all changed and untracked files and relevant surrounding code at the user's request.

- Scope/correctness review: no actionable findings. Both extracted modules have concrete dependency-boundary purposes. Route values, navigation types, history classification, subscription timing, and store ownership remain unchanged; no unrelated cleanup or extra abstractions were found.
- Quality/organization/evidence review: no actionable implementation findings. One low-severity documentation finding was corrected: the scratch identity check uses the mounted instance's constructor and cannot establish equality with the current module export. The validation record now states that limitation and explicitly identifies the browser as headless.
- Reviewers relied on the recorded passing test suite/build and browser checks. No implementation changed during this review, so those checks were not rerun. Historical reproduction, mocked API coverage, and mixed UI/store replacement limits still apply.

### Limits

- Simultaneously restoring UI and store source files produced two transient `Must call use hook for AppStore in context` page errors before Vite automatically reloaded and recovered the workspace. The tested sequential edits/restores produced no such errors. These were captured browser error events; a visible error flash was not verified. The class-keyed registry architecture is intentionally preserved; this change does not make simultaneous store/component replacement atomic.
- Historical browser reproduction before/after PR #116 was not performed. Git history confirms dependency introduction, not historical runtime behavior.
- Browser validation uses mocked API responses and Chromium; it does not exercise live backend integration or other browser engines.
