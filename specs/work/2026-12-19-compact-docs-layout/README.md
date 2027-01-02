# Compact document typography

Status: Complete

## Scope

Separate consecutive paragraphs by 0.5em (8px at the current body size) in reading and editing modes. Extend the 1em top margin from H1 and H2 to H3 and H4. Preserve line heights, spacing below headings, compact lists and tables. This is a presentation change, not a change to stored documents.

## Implementation and verification

1. Added the gap to the [shared document prose utility](../../../StepWise.UI/src/editor/typography.css) only where one paragraph follows another, excluding list content. The existing editor table styles keep cell paragraphs compact.
2. Added [Widgets → Editor → Typography](../../../StepWise.UI/src/widgets/Editor/Editor.stories.tsx) using the real editor with all six heading levels, wrapped prose, a hard break, inline marks, lists, a quote, code, a table and a note.
3. Verified in Storybook with Chromium in light and dark themes, reading and writing. Body and quote paragraphs had 8px gaps, lines remained 20px apart and a hard break produced two lines in 40px. List items and multi-paragraph list and table content had no added gaps. TypeScript build and Git whitespace checks passed.

Independent correctness, simplicity and architecture reviews of the CSS and story found no issues requiring changes.

## Heading spacing follow-up

The story exposed a larger gap above H3 than H2. Grouped H1–H4 under one 1em top margin. In Chromium, the gaps after ordinary text measured 32, 24, 20 and 16px respectively. An opening H3 had no top margin. Storybook checks in both themes and modes confirmed unchanged line heights, bottom margins and paragraph spacing. All three independent reviews of the heading change found no issues.

## Stylesheet extraction

Moved the approved `prose-doc` utility verbatim to [typography.css](../../../StepWise.UI/src/editor/typography.css), imported once by [main.css](../../../StepWise.UI/src/main.css). The production CSS was byte-for-byte identical before and after the move. Computed styles, element geometry and settled screenshots of the Typography story matched in light and dark themes in both read and write modes. Independent correctness, simplicity and architecture reviews found no issues.
