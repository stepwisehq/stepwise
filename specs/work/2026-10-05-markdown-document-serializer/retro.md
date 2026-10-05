# Retrospective — document-to-Markdown converter

Completed 2026-10-05. See the [work record](README.md) for scope and validation.

- Building one Markdig AST and rendering once kept structural output small and understandable. Normalization still needs deliberate syntax metadata and narrowly scoped handling for arbitrary editor literals, destinations, and code whitespace.
- Full-document reimport comparisons exposed real dependency behavior. In particular, GFM table-code escaping and the existing legacy table parser disagree. Explicit expected documents and a separate GFM-rendering assertion made that limitation visible without changing the importer.
- Rich HTML stayed simpler when cell widths belonged to each cell rather than reconstructing a column grid across spans. Shared mark grouping and image resolution prevented the Markdown and HTML paths from drifting.
- Browser inspection complemented string fixtures: it verified actual list starts, spans, alignment, and percentage sizing while keeping destination sanitization claims separate.

A concrete future caller should own URL resolution and publishing policy. If that caller needs exact reimport of table code containing pipes, evaluate switching the parser to GFM table rules as separate work with importer regression tests. Rich HTML import and editor-state fidelity remain separate product decisions.

## AngleSharp follow-up

A second DOM-based writer made escaping and node ownership library responsibilities. It shares document policy helpers while keeping DOM construction explicit. Comparing complete parsed DOM shapes is more useful than requiring identical entity spelling from two HTML serializers. Both implementations were initially available for comparison. The user subsequently selected AngleSharp; it is now the active writer and the string-based implementation has been removed.


## Adopting AngleSharp

Three integration assertions failed solely because the serializers spelled equivalent HTML differently. Comparing complete DOM shapes and rendered values preserved the behavioral guarantees without forcing AngleSharp to imitate the previous string encoder. Keep exact assertions for Markdown syntax and newline conventions; use semantic assertions for rich HTML.

## Feedback corrections

HTML escaping alone does not protect literal Markdown between inline HTML tags. A focused AngleSharp text formatter now encodes Markdown punctuation for inline fallbacks while leaving complete HTML blocks and attribute formatting native. Regression expectations must describe the intended rendered HTML independently: rendering both expected and actual Markdown can reproduce the same error on both sides. Trailing breaks also need rendered-output checks because a terminal Markdown backslash does not produce a break. Keeping marked-group conversion and its eligibility decision local and separately named improved readability without expanding the design.
