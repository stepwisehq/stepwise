# Router migration retrospective

## Lessons

- A code-based TanStack route tree fits the existing flat routes without introducing layouts, loaders, or file-generation tooling. Registering the router type and using native navigation/link APIs removes the need for handwritten parameter inference.
- Query codecs are observable behavior. TanStack's default JSON conversion differs from URLSearchParams for numeric-looking strings and repeated keys; authentication tokens and continuation URLs need explicit regression coverage.
- Browser lifecycle checks complement memory-router tests. During navigation, location and committed parameters can temporarily differ. Read route identity/parameters/search from match-scoped APIs. Only effects that also need global URL/history metadata wait for idle status; no loading UI is needed.
- Preserve history semantics explicitly when moving between routers. The existing page/execution reload rule distinguishes back/forward navigation from pushes to the already-active page. Matches do not carry history action/entry identity, so the small history adapter remains justified.
- Correct ownership before adding coordination. Execution restoration called a state setter that navigated back to the same URL. Separating state-only restoration from the explicit user-open action removed that feedback loop and its processed-location tracking workaround.
- Independent behavior and type-safety reviews found or checked migration risks without adding unrelated architecture. Targeted browser tests caught the redirect loop that static review and router-only tests missed. Comparing the failing document/execution journey against the original frontend proved another lifecycle regression instead of misclassifying it as a baseline issue.
- Keep regression tests for durable product behavior and application routing/type contracts. Remove assertions on private library flags or generic library mechanics. The browser cases, history-action adapter test, and restoration-versus-opening store tests remain valuable after migration.

## Remaining validation limits

- Browser coverage exercises page and execution POP reload, new document navigation, full login continuation, and the complete publication/execution journey. Cancellation of asynchronous default-workspace resolution remains source-reviewed.
- The original-frontend comparison and final document/execution journey results are recorded in the work record.
- Admin filtering fails identically on the original frontend and remains outside this migration's scope.
- No additional layout/loading/data-fetching work, unrelated UI fixes, dependency upgrades, commits, or publishing were included.
