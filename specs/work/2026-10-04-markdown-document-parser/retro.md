# Markdown document parser retrospective

Completed 2026-10-04.

## Lessons

- Direct Markdig AST conversion and ProseMirror content matching were sufficient. A small parser can preserve unsupported content without introducing a rendering framework or changing the editor schema.
- Testing the actual application schema exposed its defaults and restrictions. Keep table paragraph attributes explicit rather than mutating default attribute dictionaries; the fixture now verifies that ordinary paragraphs after a table retain left alignment.
- StepWise.ProseMirror 0.1.14's `Fragment.FromArray` merges each text node with the previous input node instead of the accumulated result. Three consecutive nodes with identical marks lose their earliest text. Local coalescing before model construction avoids that bug; fixtures involving soft breaks, entities, and literal HTML cover the behavior.
- Markdig pipe-table cells leave `ColumnIndex` at `-1`; use their position within the row for column alignment. Code line slices and their newline metadata preserve whitespace without extracting fenced source manually.
- Declarative MSBuild content items with repository-relative links correctly package documentation for both build and publish. Inspect evaluated target paths and compare output bytes to source to verify packaging, including duplicate destinations and exclusions.
- A packaged README works well as a broad smoke test when assertions focus on validity, meaningful text, and round-trip equality. Exact conversion behavior belongs in small inline fixtures.
- Flattening image descriptions must use nested images' alt attributes: image nodes are leaves with empty `TextContent`. Review feedback identified this case; simple and deeply nested image fixtures now cover it.

## Suggested follow-ups

- Revisit the text-coalescing workaround when updating StepWise.ProseMirror; confirm the upstream merge behavior before removing it.
- When document import becomes a product feature, call this parser at the existing Documents boundary and keep file access, persistence, and relative-asset policy with that caller.
- If richer nested Markdown becomes necessary, update the server and editor schema together as a separate decision; retain the current literal fallback until both support those structures.
