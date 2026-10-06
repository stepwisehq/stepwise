# React Flow viewer upgrade retrospective

Completed 2026-10-05. See [results and validation](./README.md#implementation-results).

## Lessons

- The existing MobX ownership boundary works with React Flow v12. Observable step references can remain in typed node data, with observer components handling label changes and the computed projection rebuilding graph objects for topology changes. Browser evidence did not justify cloning or another store.
- Viewer restrictions need to cover both graph gestures and navigation controls. Disabling connection/reconnection/deletion props and hiding the Controls interactivity toggle preserves navigation and temporary arrangement without suggesting authoring.
- Accessibility copy is part of viewer behavior. React Flow's default descriptions advertised Delete even with keyboard deletion disabled; its supported `ariaLabelConfig` fixed that locally.
- Correct fixtures matter before upgrades. The invalid starting-step reference hid the v11 graph; fixing it first established a meaningful comparison.
- Storybook hooks should create fresh domain instances on every rerun. Executing the play functions and checking `storyFinished` results caught v12's changed roles and case-sensitive control labels that a Storybook build alone would not catch.
- Restart the development server after replacing a large dependency. Live optimizer caches temporarily mixed React modules during the package swap; a clean restart resolved it without application changes.
- Keep lockfile review narrow. pnpm changed an unrelated optional Rollup peer resolution during remove/add; restoring that resolution retained scope and still passed frozen installation.
- Browser drag checks should assert movement and relationships, rather than assume an exact pointer delta: React Flow's drag threshold affects the resulting offset. SVG edge selection should target an exposed point on the path; temporarily overlapping nodes can obscure it.

## Suggested follow-ups

These are separate work, not requirements left incomplete by this upgrade:

- Investigate the unchanged Editor/OrgCtx/SignalR warnings observed during application navigation.
- Diagnose the optional embeddings container startup health separately from frontend validation.
- If the repository adopts automated Storybook browser execution in CI, include these five interaction stories. They already use the existing `storybook/test` pattern and require no fixture persistence.

Persistent positions, document selection synchronization, automatic layout, and visual workflow authoring remain outside this work's scope.
