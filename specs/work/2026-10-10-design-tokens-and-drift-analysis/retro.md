# Retrospective

- Preserve a source-backed visual baseline before consolidating roles. The approved page-tree palette, compact typography, and logo variants need their own meaningful tokens; mapping everything to a generic accent/content role introduced drift during implementation and was corrected in review.
- Separate foreground emphasis from filled-background pairs. Dark-mode foreground accents become lighter, so reusing them beneath white text can break contrast. The filled-role contract and browser measurements caught this for actions, badges, and destructive menu items.
- Tailwind `@theme inline` utilities use their underlying runtime variable. Forced-color overrides to a public alias alone do not affect those utilities. Use system colors for custom visuals and browser-owned adjustment for ordinary controls.
- Preserve inherited line-height when moving a compact v3-style font-size configuration into a v4 theme. Resetting the default text namespace avoids silently importing larger per-size line heights.
- Storybook is useful only when fixtures still model application context. Explicitly activating the fixture workspace restored all four page-list interaction stories after workspace scoping changed elsewhere.
- Zero-height drop indicators are intentionally outside layout flow. Browser tests should wait for their attachment and inspect the painted pseudo-element, rather than waiting for the zero-height parent to be visible.
- Keep executive choices visible. The user should be involved in redesign or broader palette standardization; implementation review should independently catch accidental visual changes during token migration.

Follow-ups are optional: add durable visual baselines for the representative state stories if future styling migrations warrant the maintenance cost, and revisit the prior native-pointer Escape report only with interactive reproduction. Neither requires speculative production changes in this pass.
