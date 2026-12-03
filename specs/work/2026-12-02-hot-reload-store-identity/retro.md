# Hot reload retrospective

## Lessons

- Shared route constants should not import router construction or screens. A route migration can introduce a dependency cycle without changing store code or its lifecycle assumptions.
- A present React context does not imply that a class-keyed store registry can find a newly evaluated class. Compare the requested class identity with the registry's original key when refresh clears an HMR-only lookup failure.
- Extracting constants alone is insufficient if a screen still imports a helper from the router-construction module. Keep shared route values and history classification free of screen dependencies.
- Inspect emitted runtime imports, not just textual imports: imports used only as types disappear during transpilation and do not create browser runtime cycles.
- Unit tests and production builds cannot establish hot-reload behavior. Exercise repeated component edits with mounted providers, then verify that a store-class edit either updates safely or reloads the document.

## Scope and follow-ups

- Store registration remains keyed by class identity. The fix corrects the dependency boundary while preserving the existing architecture.
- Simultaneous UI/store rewrites can briefly render against stale identities before Vite's full reload recovers. Sequential UI edits and store-triggered reloads were verified clean; eliminating every transient mixed-update error would require separate consideration of store HMR handling.
- Unrelated workflow and step-settings cycles were identified but left outside this fix.
- Git history establishes that PR #116 introduced the relevant dependency path. A historical browser comparison around that commit has not been performed.
