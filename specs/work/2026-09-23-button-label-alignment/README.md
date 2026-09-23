# Button label alignment

Status: Complete; ready for user visual review.

## Scope

Center button labels using their capital-letter metrics, reduce oversized large-button icons, and expose all sizes together in Storybook for visual review.

## Changes

- Apply `text-box: trim-both cap alphabetic` through the shared button text context. Browsers without support ignore the declaration and retain line-box centering.
- Normalize raw string/number labels alongside element children through the same text context, preserving explicit elements and existing text-only grouping. The alignment story includes the production icon-plus-raw-`Create Step` shape at every size.
- Use minimum heights of 24px for xs/sm and 40px for lg; retain the existing 32px medium height. This keeps controls usable when text trimming removes line-box space.
- Remove small buttons' implicit `h-full`; in the expanded flex-column story it stretched each button to its group's height.
- Reduce large icons from 28px to 20px. Toggle buttons inherit the shared button styling and composition.
- Expand the alignment story with every size, leading/trailing icons, text-only and icon-only controls, descenders, and enabled/disabled variants.

## Validation

- `pnpm exec tsc -b`: passed.
- Storybook visual review: passed in the shared Chromium browser. Verified text trimming is active, all text/icon combinations share 24px (xs/sm), 32px (md), and 40px (lg) heights, and large icons render at 20px.
- Feedback verification: all 12 raw `Create Step` examples (four sizes, three variants) render the original SVG beside a trimmed label span with unchanged control heights. TypeScript and diff checks passed again.
- `git diff --check`: passed.

## Review

The preceding browser investigation confirmed that flex boxes were already centered, while Inter's capital-letter area sat slightly high. Text trimming improved that alignment without a font-specific pixel offset.
