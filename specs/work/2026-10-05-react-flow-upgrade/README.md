# React Flow v12 upgrade and workflow viewer

## Status

- Started: 2026-10-05.
- Status: Complete; implemented and validated on 2026-10-05 (America/Chicago).
- Scope: Upgrade React Flow and make the existing canvas an explicitly non-editing workflow viewer.
- Validation: Baseline and upgraded UI tests/builds, Storybook build, frozen-lockfile installation, diff checks, Chromium interaction stories and pointer checks, light/dark visual inspection, and isolated Aspire application panel/resize checks completed. See actual results and limitations below.

## Goal and decisions

Replace `reactflow` 11.7.0 with `@xyflow/react` 12.12.0 while retaining the existing workflow-to-graph architecture. The version was checked against the npm registry during planning; pin this target rather than expanding into unrelated dependency upgrades.

The user discussed the distinction between preserving temporary canvas edits and making the canvas a viewer, then requested this implementation handoff. Use the recommended viewer direction:

- Keep pan, zoom, fit-view, minimap, node/edge selection, and temporary node dragging.
- Disable creating connections, reconnecting edges, and deleting nodes or edges.
- Selection remains local canvas selection; do not add synchronization with the workspace's selected step.
- Dragged positions remain temporary. Reopening the view or rebuilding the graph from the workflow restores generated positions, as today.
- Workflow data remains authoritative. Canvas interactions must not change or save the workflow definition.
- Preserve the initial viewport, vertical layout, node contents, and read-mode step rendering.

This intentionally replaces the earlier proposal to preserve every canvas interaction. The current canvas offers connection and deletion interactions that only change local React state; retaining them would misleadingly suggest workflow editing is supported.

## Pre-upgrade architecture and evidence

- [UI package](../../../ui/package.json) declares `reactflow: ^11.7.0`; the [workspace lockfile](../../../pnpm-lock.yaml) resolves 11.7.0. React 18 satisfies the checked v12.12.0 peer requirements.
- [Designer](../../../ui/src/widgets/Designer/Designer.tsx) observes a MobX-computed graph and feeds it into React Flow's `useNodesState` and `useEdgesState`. Its effect replaces graph state when the computed workflow graph changes. `onConnect` currently only updates local edges.
- [WorkflowToNodes](../../../ui/src/widgets/Designer/util.ts) projects `Workflow.stepList` into step nodes spaced vertically by 100 pixels and edges following each step's `next` reference. It currently returns `[any[], any[]]`.
- [StepNode](../../../ui/src/widgets/Designer/StepNode.tsx) is a MobX observer wrapping `WorkflowStepInfo` in read mode, with top and bottom handles. Node data contains an observable domain step object.
- [Workflow](../../../ui/src/stores/WorkflowDefinition.ts) owns the definition, step relationships, and `updateFromDefinition`. Keep this ownership boundary.
- [PageContent](../../../ui/src/screens/shell/pageContent/PageContent.tsx) embeds the designer in the workflow view. No shell layout changes are planned.
- [Designer story](../../../ui/src/widgets/Designer/Designer.stories.tsx) has a broken fixture: `startAt` is `Step1`, while the first step is named `Start`. Correct this to establish a populated baseline.
- The [v12 migration guide](https://reactflow.dev/learn/troubleshooting/migrate-to-v12) requires the package/import changes and describes new node typing and immutable node updates. This integration does not use the removed measurement, parent-node, or internal-store APIs.

## Implementation phases

### 1. Establish a usable baseline

1. Read repository instructions and inspect the current worktree before making changes. Preserve other work.
2. Run `pnpm install --frozen-lockfile`, then the existing UI tests and production build. Record unrelated baseline failures without expanding scope.
3. Fix the Designer story's starting-step reference. Inspect the populated story on v11 before migrating: two step nodes, one edge, working navigation and temporary dragging.

Acceptance: the starting graph is visible, and baseline results are recorded here.

### 2. Upgrade and constrain the viewer — depends on phase 1

1. Replace `reactflow` with exact `@xyflow/react` version 12.12.0 through pnpm; review the dependency and lockfile diff for unrelated changes.
2. Update the Designer to the named `ReactFlow` export and `@xyflow/react/dist/style.css`. Update handle and type imports to the new package.
3. Define a custom workflow node type alongside `WorkflowToNodes`, carrying the existing step reference and label. Return typed node and edge arrays and explicitly exclude absent edges. Reuse the type in the node state hook and `NodeProps` for the custom node. Avoid a separate types module for this small integration.
4. Retain the existing MobX observers and React Flow state hooks. Generate new node/edge objects when rebuilding the graph; do not replace the observable domain model or add another store.
5. Remove the connection callback and its unused `addEdge`/callback imports. Disable connections and reconnections using React Flow's supported props (`nodesConnectable={false}`, `edgesReconnectable={false}`), and disable keyboard deletion with `deleteKeyCode={null}`. Check the pinned API types during implementation.
6. Keep handles as edge anchors without allowing connection gestures. Keep selection and temporary dragging enabled. Keep the minimap and navigation controls, but hide the Controls interactivity toggle (`showInteractive={false}`) so it cannot re-enable connection behavior through internal state.
7. Remove the unused callback and style constant in StepNode while typing its props. Preserve its visual markup and read-mode rendering.

Acceptance: v12 compiles, the graph renders, and the canvas supports navigation and temporary arrangement without topology editing.

### 3. Add focused interaction coverage — depends on phase 2

Extend the existing Designer stories using the `storybook/test` play-function pattern in the [AlertDialog story](../../../ui/src/components/AlertDialog/AlertDialog.stories.tsx). Keep fresh workflow instances per interaction fixture so reruns do not inherit mutations.

Cover these behavioral cases:

- A valid two-step workflow renders both step labels and its edge.
- Changing an observable step label updates the rendered node without changing topology.
- Updating the definition through the existing domain API updates the graph's nodes and edges. This is an externally supplied workflow update, not a canvas editing feature.
- An empty workflow renders without errors.
- Selecting a node or edge and pressing Backspace/Delete leaves the graph intact.

Use real-browser checks for pointer dragging and disabled handle/reconnection gestures. Keep tests focused on these integration boundaries; do not introduce a new test framework or unit tests that merely restate the simple projection code.

Acceptance: the browser-executed interaction stories pass and can be rerun successfully. Building Storybook alone does not count as executing its tests.

### 4. Verify and finish — depends on phases 2 and 3

The independent automated checks can run in parallel after implementation:

- `pnpm --dir ui test:run`
- `pnpm --dir ui build`
- `pnpm --dir ui build-storybook --disable-telemetry`
- `git diff --check`

Also verify the updated lockfile with `pnpm install --frozen-lockfile` after dependency edits are complete.

In a real browser, verify:

1. The populated and empty stories load without new browser errors or React Flow warnings; interaction stories actually execute and pass.
2. Nodes, edges, handles, minimap, background, zoom controls, and fit-view render correctly.
3. Pan, zoom, selection, and temporary node dragging work. Edge endpoints follow dragged nodes.
4. Dragging from handles creates no edge; reconnection is unavailable; Delete/Backspace removes neither selected nodes nor selected edges. No control can unlock these editing actions.
5. Canvas interactions do not change `workflow.toDefinition()` or trigger a workflow save. A remount restores generated positions.
6. Observable labels and externally updated workflow topology refresh correctly, including after local dragging.
7. The existing light and dark themes remain usable without adding new theme integration or redesigning custom nodes.
8. The application's workflow view renders inside its existing panels, including after a panel/window resize. Use the repository's Aspire lifecycle skills if starting the full application; inspect current resources before starting additional instances.

Review the final diff for scope, type safety, state ownership, and accidental workflow mutation. Update this README with completed phases, exact validation results, and any remaining limitations. Add `retro.md` here for lessons and suggested follow-ups when implementation is complete. Do not describe unexecuted checks as passed.

## Files to modify

- [ui/package.json](../../../ui/package.json) — replace the dependency.
- [pnpm-lock.yaml](../../../pnpm-lock.yaml) — regenerate with pnpm.
- [Designer.tsx](../../../ui/src/widgets/Designer/Designer.tsx) — imports, typed state, and viewer interaction configuration.
- [StepNode.tsx](../../../ui/src/widgets/Designer/StepNode.tsx) — imports, typed props, and removal of unused code.
- [util.ts](../../../ui/src/widgets/Designer/util.ts) — shared custom node type and typed graph projection.
- [Designer.stories.tsx](../../../ui/src/widgets/Designer/Designer.stories.tsx) — corrected fixture and focused interaction coverage.
- This README and a completion-time `retro.md` — progress, evidence, and lessons.

## Scope boundaries

Excluded: persistent positions, workflow authoring through the canvas, document-editor synchronization, automatic layout, branching semantics, execution-status display, new theme styling, React or other unrelated upgrades, backend/schema/API changes, and broad cleanup.

The main integration risk is observable step data inside React Flow nodes. Preserve the current model and observer boundary; make a narrowly targeted adjustment only if the browser checks demonstrate a v12 regression. Do not add defensive cloning, subscriptions, or abstractions preemptively.

## Implementation handoff

Read this plan and the repository instructions, then implement all phases. The requested outcome is the v12 upgrade with the viewer behavior above, not the earlier preserve-all-interactions proposal. Keep work local unless the user separately requests a commit, push, or pull request. Finish with the changes made, validation results, and any unresolved limitation.


## Implementation results

All four phases are complete. The original phases above describe the agreed scope; this section records what actually ran.

### Baseline

- Read the repository `AGENTS.md` before implementation. The only initial untracked content was this work-plan directory; no other changes were overwritten.
- `pnpm install --frozen-lockfile` passed before dependency edits.
- `pnpm --dir ui test:run` passed: 12 test files, 74 tests passed, 1 skipped.
- `pnpm --dir ui build` passed, including TypeScript compilation.
- Corrected the starting-step reference to `Start` and inspected the v11 story in Chromium before upgrading. Two labeled nodes and one edge rendered. Pointer dragging moved the first node from (300, 100) to (380, 130); zoom and pan changed the viewport as expected.

### Upgrade and viewer behavior

- Replaced `reactflow` with exact `@xyflow/react` **12.12.0**, retaining React 18.2.0 and all unrelated direct dependency versions.
- Updated named imports and stylesheet; checked the pinned declaration files for viewer props and custom node typing.
- Added `WorkflowNode` beside the projection, reused it in the node state hook, React Flow component, and `NodeProps`. Projection returns `[WorkflowNode[], Edge[]]`; `flatMap` omits absent edges without nullable entries or casts.
- Preserved the MobX computed projection, observable step references, observer components, and local React Flow state hooks. Rebuilds construct fresh graph objects; no additional stores, cloning, subscriptions, or persistence were added.
- Disabled connection creation, edge reconnection, and keyboard deletion. Removed the local connection callback and the Controls interactivity toggle. Kept both handles as anchors, selection, temporary dragging, default viewport, vertical spacing, read-mode content, minimap, controls, and background.
- Browser inspection found that React Flow's default screen-reader descriptions still advertised deletion. Overrode only the two descriptions through `ariaLabelConfig` to describe the enabled viewer interactions.
- Removed StepNode's unused callback/style and consolidated the story viewport decorator without changing application layout.
- Reviewed the lockfile: changes are the React Flow package replacement, its transitive dependencies, and related dependency pruning/type-package production markers. Restored an unrelated pnpm change to Storybook's optional Rollup peer resolution; the resulting lockfile passes frozen installation.

### Storybook coverage and execution

[Designer stories](../../../ui/src/widgets/Designer/Designer.stories.tsx) now cover:

| Story | Behavior | Chromium result |
| --- | --- | --- |
| Default | Two labels and one edge render | Passed |
| ObservableLabel | Observable name change refreshes the label while node IDs and the edge remain unchanged | Passed |
| ExternalDefinitionUpdate | Domain API adds a third node/second edge, then removes nodes and edges | Passed |
| Empty | Empty workflow renders with navigation controls | Passed |
| DeletionDisabled | Select a node and an edge, press Backspace/Delete, retain the graph and definition | Passed |

`beforeEach` creates a fresh workflow for every run, including the empty fixture. All five play functions executed in real headless Chromium through the installed Playwright browser, then passed **two force-remount reruns each**. Storybook's `storyFinished` events reported `success`; no play exceptions, browser errors, or warnings occurred. Node IDs differed between populated reruns, confirming fixture freshness. The same five stories also passed two reruns each when served from the production Storybook build. This was execution of the stories, not just compilation.

### Final automated checks

| Command | Actual result |
| --- | --- |
| `pnpm --dir ui test:run` | Passed: 12 files, 74 passed, 1 skipped |
| `pnpm --dir ui build` | Passed: TypeScript and production bundle |
| `pnpm --dir ui build-storybook --disable-telemetry` | Passed |
| `pnpm install --frozen-lockfile` | Passed after final dependency edits and lockfile review |
| `git diff --check` | Passed |

The UI build retained the baseline large-chunk and Tailwind sourcemap warnings. Storybook also reported its existing ThemeDecorator TypeScript-project/docgen warning and build chunk/plugin timing warnings. pnpm reported the unrelated existing Tiptap/ProseMirror peer mismatch during dependency resolution. None was expanded into dependency or build-configuration work.

### Browser behavior and application panels

Chromium pointer/keyboard checks verified:

- Nodes, edge, all four handles, minimap, background, and zoom/fit controls render with the original viewport.
- Pan, zoom in/out, fit-view, node selection, and edge selection work. Pointer dragging changes only canvas position and the edge path follows the node.
- Backspace/Delete preserve selected nodes and edges. Handle drag and click gestures create no connection preview or edge; no reconnection handles appear, and an attempted endpoint drag retains the original edge endpoints. No control can unlock editing.
- Canvas interactions leave `workflow.toDefinition()` and `selectedStep` unchanged, emit no workflow change events, and issue no write requests. Final source review confirms the viewer has no workflow save call.
- Renaming an observable step after dragging updates its label while retaining the temporary position. A domain definition update adds nodes/edges and restores generated positions. A story remount also restores generated positions.
- Both existing light and dark themes were exercised and their screenshots visually inspected. No new theme integration or node styling was added.

For the application check, inspected running Aspire instances first and started only this worktree with `aspire start --isolated --non-interactive --apphost StepWise.AppHost/StepWise.AppHost.csproj`. The optional embeddings container was unhealthy and held the server/UI in Waiting. Stopped only this worktree's instance and restarted with runtime argument `--Search:SemanticEnabled=false`; `aspire wait ui` then reported Healthy. No source/configuration changes were needed.

Signed in through the visible development login UI in Chromium and created an owned runbook in the isolated database. The runbook starts with an empty working workflow, so supplied the two-step fixture to the mounted workflow through its existing `updateFromDefinition` API. This exercised the actual application shell and panels without adding authoring or persistence:

- Canvas bounds before resize: **900 × 879**.
- Expanding the right panel reduced the canvas to **800 × 879**.
- Resizing the browser from 1600 × 1000 to 1440 × 850 produced **690 × 729**.
- The graph remained visible; temporary dragging and deletion prevention worked. No canvas API writes occurred, the in-memory definition stayed unchanged, and the persisted workflow response before/after was identical. Deleted the owned runbook after verification.

No canvas errors or warnings occurred during those application checks. Initial login/editor navigation did report warnings/errors from unchanged code: Editor's set-state-during-render warning, SignalR's connection-stopped-before-start error, an OrgCtx MobX action warning, and an uncontrolled-to-controlled warning. These remain outside this upgrade's scope.

### Review, limitations, and cleanup

- Reviewed the final changes for typing, immutable graph rebuilding, MobX ownership, viewer constraints, unintended definition mutation, and scope. Changes stay in the planned files and this work record.
- All required checks were executed successfully. The existing skipped UI test remains skipped. Full application validation used semantic search disabled and an externally supplied domain fixture; persisted document-to-workflow authoring and semantic search were not tested.
- Chromium was used; Firefox, WebKit, and touch-device gestures were not executed and were not required by this plan.
- Validation helper scripts and screenshots were temporary, outside the repository. No new test framework or package was introduced.
- Stopped this worktree's Aspire instance, the standalone Storybook server, and the temporary static Storybook server after verification; other running instances were left untouched.
- No commit, push, or pull request was created.

Lessons and optional follow-ups are recorded in [retro.md](./retro.md).
