# Plan: Document-to-Markdown converter

## Status

- Started: 2026-10-05.
- Status: Complete; implementation, focused tests, Release build, rendered-output inspection, and final review passed on 2026-10-05.
- Scope: A standalone document-to-Markdown converter, colocated tests, and concise feature documentation.
- User decisions: Use Markdig, support embedded HTML for rich content, accept a caller-provided image URL resolver, and leave the editor's table-merging capabilities unchanged.

## Goal and design priorities

Create an elegantly simple, readable companion to the existing [MarkdownDocumentParser](../../../server/src/Documents/MarkdownDocumentParser.cs). Convert a StepWise ProseMirror document into useful Markdown, using embedded HTML when Markdown cannot express its content.

**Elegant simplicity and easy understanding are acceptance criteria.** A developer should be able to follow the public entry point, node mappings, and output rules without navigating a framework of abstractions. This is a product feature and a strong foundation for the next concrete use case, not a general-purpose serialization library.

- Favor direct mappings, descriptive names, modern C#, and focused recursive methods.
- Let Markdig handle the structure it already understands. Add custom behavior only for verified gaps in generating Markdown from editor-created content.
- Keep related logic together. Separate the HTML writer only because it owns a distinct output concern; do not create a class or file for every node or mark.
- Share actual common behavior, particularly image resolution and mark handling. Avoid duplicated conversion branches and speculative extension points.
- Keep the public API small. No interfaces, registries, factories, options hierarchy, or custom intermediate document model.
- Prefer a clear, documented limitation to complicated machinery for preserving every editor detail.
- Keep comments focused on non-obvious reasons and library constraints. Put the supported behavior and limitations in feature documentation.

## Existing architecture and research

- [MarkdownDocumentParser.Parse](../../../server/src/Documents/MarkdownDocumentParser.cs) returns `StepWise.Prose.Model.Node`. The new converter consumes that model, not a database `Doc` entity or a JSON string.
- The parser supports CommonMark structures plus pipe tables, strikethrough, and automatic links. Unsupported structures are preserved as literal text; the exporter must escape that text so reimport does not accidentally interpret it as formatting.
- The authoritative [v0 schema](../../../server/lib/schemas/v0.json) defines paragraphs, headings, lists, quotes, code, images, tables, alerts, embeds, metadata, and workflow nodes. Its blockquote and list-item content restrictions remain unchanged.
- [Directory.Packages.props](../../../Directory.Packages.props) already pins Markdig 1.4.0, and the [server project](../../../server/StepWise.Server.csproj) already references it. No package change is planned.
- Inspection of the installed Markdig 1.4.0 implementation confirmed that `NormalizeRenderer` and `NormalizeTableRenderer` provide structural Markdown output. They assume a Markdown syntax tree with appropriate syntax metadata; they are not a complete arbitrary-text serializer. Literal escaping, destinations, emphasis boundaries, code delimiters, and table-pipe handling need focused coverage.
- [Parser tests](../../../server/src/Documents/MarkdownDocumentParser.test.cs) load the real schema from build output without a database, running server, or V8 initialization. Follow that pattern, including behavior-focused names and object-level comparisons.
- The [editor](../../../ui/src/widgets/Editor/Editor.tsx) resolves uploaded-image IDs using the site origin and organization. The [image component](../../../ui/src/editor/nodes/image/Component.tsx) prefers the ID-derived URL over `src` and treats width as a percentage.
- Cell merging is already exposed by the [table menu](../../../ui/src/widgets/Editor/controls/Table.tsx) and its [command handlers](../../../ui/src/widgets/Editor/controls/index.ts). The current Tiptap table extension has no `allowMerging` configuration switch.
- A direct GitHub Markdown API check on 2026-10-05 retained both `colspan` and `rowspan` in rendered HTML. Pipe-table syntax cannot express spans, but that does not require removing cell merging from the editor. HTML support still varies by destination.

## Public boundary and ownership

Add `MarkdownDocumentSerializer` in `StepWise.Documents` with synchronous `Serialize(Node document, Func<string, string?>? resolveImageUrl = null)` returning a string.

- Accept a schema-valid document root; do not mutate it.
- Use a fresh writer and renderer state for every call.
- Convert document nodes into Markdig blocks and inlines, then render through `NormalizeRenderer`. Register the built-in pipe-table renderer through normal Markdig pipeline setup.
- Keep small, necessary rendering adjustments local to the serializer.
- Use the small internal `AngleSharpDocumentHtmlWriter` for rich-content fallback (adopted in the follow-up below). Share meaningful common helpers without introducing a renderer framework.
- File I/O, HTTP context, authorization, persistence, and asset resolution belong to the caller. The resolver is the only integration hook needed now.
- No DI registration or change to the existing parser's behavior is required.

## Conversion contract

| Document content | Output |
| --- | --- |
| Paragraphs and headings | Paragraphs and ATX headings preserving heading level |
| Bold, italic, strike | Markdown emphasis, including combined marks |
| Inline code | Code spans with suitable delimiter length and boundary-space handling |
| Code blocks | Fenced code preserving language and content subject to the normalization below |
| Bullet and ordered lists | Markdown lists retaining nesting, multiple paragraphs, and ordered start |
| Blockquotes and hard breaks | Markdown equivalents |
| Links | Inline links preserving destinations |
| Ordinary images | Markdown images preserving resolved source, alt text, and title |
| Simple tables | Pipe tables preserving header/body structure and column alignment |
| Underline, superscript, subscript, highlight | Inline HTML using `u`, `sup`, `sub`, and `mark` |
| Non-default paragraph/heading alignment | HTML retaining alignment |
| Resized images | HTML retaining percentage-based sizing |
| Rich tables | HTML retaining individual header/body cells, spans, explicit widths, and block content |
| Alerts | HTML blockquote with a visible alert label and rendered contents |
| Embeds | HTML iframe using its source, accompanied by a source link |

### Tables

Use pipe tables only for rectangular tables with one complete header row followed by body rows, no merged cells or explicit column widths, one paragraph per cell, no hard breaks, and consistent supported alignment per column. Inline HTML marks may remain inside otherwise simple cells.

Use HTML for other tables, including headerless tables, mixed header/body cells in a row, multiple blocks per cell, and merged cells. Preserve each cell's actual type; do not promote a body row to a header or flatten merged cells implicitly.

### Images

When an image has an ID, ask the caller-provided resolver for its URL. If it cannot resolve the ID or no resolver was supplied, use an explicit `src` if present. If neither exists, emit a readable HTML placeholder retaining the ID and alt text. Do not invent an application URL inside the converter.

Preserve relative source URLs. Do not fetch, copy, embed, or verify image assets.

### Text, formatting, and HTML

- Escape text that resembles Markdown or HTML, including literal fallback content from the parser and URLs that should remain unlinked text.
- Compose formatting across adjacent text nodes so shared links and marks remain coherent. Respect the schema's existing mark order and code exclusions.
- Use inline HTML when Markdown delimiters cannot reliably express a particular formatting boundary.
- When an entire block uses HTML, render its descendants as HTML too. Do not rely on destinations interpreting Markdown inside HTML blocks.
- Encode text and attribute values. Emit only the elements and attributes deliberately supported by the converter; do not copy arbitrary document attributes into HTML.
- Preserve link destinations and image titles containing punctuation, spaces, parentheses, quotes, and backslashes through appropriate output encoding.

### Normalization and unsupported content

- Normalize line endings to LF. Return an empty string for an empty document; terminate nonempty output with one newline.
- Preserve code content except for line-ending normalization and a final content newline when required before a closing fence. Choose fences that cannot be closed by the content.
- Omit invisible `metaData`/`keyValue` content.
- Workflow-step nodes are outside this converter's scope and produce a clear unsupported-content exception. Unknown node or mark types also fail explicitly rather than disappearing silently.
- Do not promise original Markdown formatting, preservation of extra empty paragraphs, application-only link attributes, or complete editor-state fidelity.

## Implementation phases

### 1. Boundary and initial fixtures

1. Add the serializer and colocated test class using the real application schema.
2. Establish output conventions with a basic document, empty input, and uploaded-image resolver fixtures.
3. Keep state local to each call and confirm serialization does not mutate the supplied document.

Verification: the API is synchronous and independent of application services; the first fixtures compile and pass.

### 2. Markdown conversion

Depends on phase 1.

1. Map supported blocks and inlines directly into Markdig's syntax tree using focused recursive methods.
2. Add coherent mark/link grouping across adjacent inline nodes.
3. Configure structural rendering and simple pipe tables through Markdig.
4. Address verified rendering gaps with small local helpers or renderer overrides: literal escaping, link/image destinations, emphasis boundaries, code delimiters and spaces, and pipes inside cells.
5. Keep escaping ownership explicit so table text is not escaped twice.

Verification: exact-output fixtures and reimport tests cover each supported structure and its important edge cases.

### 3. HTML fallback

Depends on phase 1. Can proceed alongside phase 2 once common helper boundaries are established; no parallel agents are required.

1. Add the internal HTML writer with explicit mappings for the current schema.
2. Implement rich-table selection and preserve cell types, spans, widths, and child blocks.
3. Implement rich marks, alignment, resized images, alerts, and embeds.
4. Reuse image resolution and common formatting decisions across Markdown and HTML paths.
5. Implement documented metadata omission and unsupported-node behavior.

Verification: fixtures validate rich HTML, encoded content, mixed Markdown/HTML output, and unresolved-image behavior.

### 4. Interoperability, documentation, and completion

Depends on phases 2 and 3.

1. Complete focused tests for nested lists, ordered starts, overlapping marks, literal fallback content, code whitespace/delimiters, images, and simple/rich tables.
2. Add a smoke test using the already packaged [orchestration README](../../../server/src/Orchestration/README.md). Parse, export, and reparse; validate the resulting document and useful content without snapshotting evolving prose or claiming universal document equality.
3. Add concise [Documents feature guidance](../../../server/src/Documents/README.md) covering the API, mappings, normalization, and limitations.
4. Run the checks below and review the implementation against the simplicity criteria.
5. Record actual results here, mark the work complete only after validation, and add a short `retro.md` with lessons and concrete follow-ups.

## Verification

- Assert exact Markdown for small canonical fixtures.
- Reimport Markdown-only fixtures using the existing parser, call `Node.Check()`, and compare complete expected document shapes using `Node.Eq()` or object-level JSON comparisons. Make intentional normalization explicit in each fixture rather than hiding arbitrary differences behind a broad normalizer.
- Cover accidental syntax and automatic links, nested/overlapping formatting, leading/trailing spaces around marks and code, embedded backticks and fences, list starts and nesting, quoted destinations/titles, and pipes in both ordinary and code-formatted table cells.
- Test rich HTML separately, including mixed header cells, spans, multiple blocks in cells, alignment, resized images, rich marks, alerts, embeds, and text/attributes requiring encoding.
- Verify ID resolution, explicit-source fallback, unresolved placeholders, metadata omission, and explicit rejection of workflow or unknown content.
- Verify input immutability and deterministic repeated calls.
- Run `dotnet test server/StepWise.Server.csproj -m:1 --configuration Debug --filter "FullyQualifiedName~MarkdownDocumentParserTests|FullyQualifiedName~MarkdownDocumentSerializerTests"`.
- Run `dotnet build server/StepWise.Server.csproj -m:1 --configuration Release`.
- Inspect representative rendered output for nested lists, mixed formatting, rich tables, aligned text, and resized images. Distinguish converter output correctness from a destination's HTML sanitization or styling restrictions.
- Review the final diff for unnecessary abstractions, duplicated rendering policies, unrelated changes, and clarity of the main conversion path.

## Critical files

- [MarkdownDocumentSerializer.cs](../../../server/src/Documents/MarkdownDocumentSerializer.cs) — new public boundary, Markdig mapping, and focused rendering adjustments.
- [AngleSharpDocumentHtmlWriter.cs](../../../server/src/Documents/AngleSharpDocumentHtmlWriter.cs) — active internal DOM-based HTML fallback helper.
- [MarkdownDocumentSerializer.test.cs](../../../server/src/Documents/MarkdownDocumentSerializer.test.cs) — new colocated behavior and interoperability tests.
- [Documents README.md](../../../server/src/Documents/README.md) — new lasting feature guidance for the parser/serializer pair.
- [MarkdownDocumentParser.cs](../../../server/src/Documents/MarkdownDocumentParser.cs) — reuse `Parse` and its dialect as the companion behavior; no behavior change planned.
- [MarkdownDocumentParser.test.cs](../../../server/src/Documents/MarkdownDocumentParser.test.cs) — reference schema loading, assertions, fixtures, and regression coverage.
- [v0.json](../../../server/lib/schemas/v0.json) — reuse the authoritative schema unchanged.

## Scope boundaries and accepted limitations

- No export endpoint, download UI, persistence integration, asset fetching, dependency upgrade, schema changes, or workflow serialization.
- No editor changes, including removal of merge/split actions or restrictions on pasted tables.
- No expansion of the importer to understand HTML. It currently preserves HTML as literal text, so HTML-rich exports do not round-trip as rich editor nodes through that parser.
- Embedded HTML is a practical fallback, not a guarantee of identical rendering everywhere. Destinations may remove iframes, styles, or other attributes even when they support HTML tables and spans.
- The MVP is a small partner to the existing parser. Future integration or richer fidelity should be driven by a concrete caller and added without obscuring the straightforward conversion path.


## Implementation results — 2026-10-05

All four phases are complete.

1. **Boundary and fixtures:** Added synchronous `MarkdownDocumentSerializer.Serialize(Node, Func<string, string?>?)`. Each call owns fresh AST, HTML writer, text writer, and renderer state. Tests cover the real application schema, image resolution, empty output, metadata omission, repeated calls, and input immutability.
2. **Markdown conversion:** Directly map nodes into one Markdig `MarkdownDocument`, then render once using `NormalizeRenderer`. Pipeline setup registers the built-in pipe-table renderer. Local link, code-span, and HTML-block renderer adjustments address destination/title encoding, code delimiters and padding, and blank-line separation. Shared mark grouping preserves coherent links and nested marks; ambiguous boundaries use explicit HTML. Neighboring lists alternate compatible Markdown markers to avoid being combined by CommonMark.
3. **HTML fallback:** Added the small internal `DocumentHtmlWriter`. Its mappings retain rich marks, alignment, percentage image widths, alerts, embeds, and each rich table cell's actual type, spans, and child blocks. Individual cell column widths are retained in `data-colwidth`; the CSS cell width is their sum in pixels. Image resolution and mark grouping are shared. Text, attributes, and embedded line endings are encoded; arbitrary document attributes are not copied.
4. **Interoperability and completion:** Added 60 serializer test cases alongside the existing 31 parser cases and concise [Documents guidance](../../../server/src/Documents/README.md). The packaged orchestration README passes parse/export/reparse validation with headings, code blocks, and useful content intact. Added [retrospective](retro.md).

### Dependency evidence

Inspected the installed Markdig 1.4.0 APIs and implementation using the repository's `dotnet-inspect` workflow, including the actual build-output assembly. Confirmed the syntax-node constructors, `StringLineGroup` initialization, renderer replacement API, pipeline table registration, code-fence metadata, and normalizer behavior. The existing package and parser remain unchanged.

`NormalizeRenderer` owns block/list/quote/heading/fence/table structure. Its defaults do not safely serialize arbitrary literal editor text, quote every destination, or pad code spans with surrounding spaces. The converter supplies narrowly scoped adjustments for those verified gaps rather than introducing a rendering framework.

### Actual validation

- `dotnet test server/StepWise.Server.csproj -m:1 --configuration Debug --filter "FullyQualifiedName~MarkdownDocumentParserTests|FullyQualifiedName~MarkdownDocumentSerializerTests"` — **passed: 91, failed: 0, skipped: 0**. Final run used the final implementation; test execution took 172 ms.
- `dotnet build server/StepWise.Server.csproj -m:1 --configuration Release` — **passed, 0 errors, 16 existing warnings in unrelated code**. No new converter warnings. Final build took 2.51 seconds.
- Exact-output and complete-document reimport fixtures cover literal syntax/HTML/automatic links, nested/shared formatting, formatting-boundary fallbacks, code spaces and delimiters, fenced-code whitespace and LF normalization, ordered starts, nested/loose/adjacent lists, image destinations/titles/resolution, and table selection/escaping. Rich HTML is tested separately. Tests explicitly cover unsupported workflow and unknown content.
- Inspected representative output through a temporary local browser preview using Markdig's GFM table mode. Browser semantics confirmed nested lists, mixed formatting, real header/body cells, preserved spans, and visible rich marks/alert labels. Computed layout confirmed ordered start 3, centered heading, right-aligned paragraph, a header with rowspan 2, body cells with colspan 2, and a loaded resized image measuring 300 px inside an 800 px container (37.5%). These checks used ordinary local styling and do not establish a destination's sanitization behavior. Scratch preview assets and the preview server are outside the deliverable.
- Final review checked the new implementation and tests for direct mappings, readable ownership, shared policies, focused methods, and scope. No interfaces, registries, factories, custom document model, new dependencies, DI registration, editor/schema/importer changes, or application integration were added. Whitespace checks passed.

### Material deviation and remaining limits

Actual dependency validation found one Markdown-only interoperability difference not established during planning: GFM needs an escaped pipe inside table code spans, but the existing parser's legacy Markdig pipe-table mode preserves that escape backslash in the imported code. The serializer emits the GFM-compatible form. Dedicated fixtures assert both the correct GFM rendering and the complete expected legacy-parser document, including the retained backslash. The importer remains unchanged, as agreed.

Rich HTML, including emphasis boundaries that require HTML, remains outside the parser's round-trip support. Destination sanitizers can remove styles, iframes, or attributes. Cell widths are retained as per-cell hints and explicit column-width metadata; identical table layout across destinations is not promised. Empty paragraphs, source formatting, and application-only link attributes are intentionally not preserved. No export endpoint, UI, persistence, asset fetching, workflow serialization, or editor/table-merging changes were introduced.

## Follow-up: AngleSharp HTML writer — 2026-10-05

- Status: Complete.
- User request: Add a second implementation of the HTML writer using AngleSharp, keeping the existing implementation available for comparison.
- Authorized scope adjustment: Add AngleSharp 1.8.3 to central package versions and the server's package references. The original no-new-dependency scope applied to the first implementation; this dependency is explicitly required by the follow-up.

Added [AngleSharpDocumentHtmlWriter](../../../server/src/Documents/AngleSharpDocumentHtmlWriter.cs). It uses `CreateElement`, `CreateTextNode`, `SetAttribute`, and document fragments to construct the HTML DOM directly, serializing the completed subtree once with AngleSharp's native HTML formatter. Each public write creates and disposes its own document. It does not generate markup strings and parse them back into nodes, configure resource loading, or fetch assets. Embedded line endings are normalized and emitted as entities so Markdown does not split an HTML block at a blank line.

The string writer remains in place and the Markdown serializer continues using it. Shared image resolution and column-width extraction were moved into the existing small helper area alongside mark grouping and tag mapping; no writer interface, factory, backend switch, or application integration was added. DOM construction owns the second implementation's mappings and escaping. Native entity spelling and escaping of quoted attribute contents can differ from the string writer, so equality is asserted on complete DOM shapes rather than markup spelling.

### Follow-up validation

- Verified AngleSharp 1.8.3 constructors, DOM creation and attachment APIs, `ToHtml`, and native text/attribute formatting with `dotnet-inspect` before implementation.
- `dotnet test server/StepWise.Server.csproj -m:1 --configuration Debug --filter "FullyQualifiedName~MarkdownDocumentParserTests|FullyQualifiedName~MarkdownDocumentSerializerTests|FullyQualifiedName~AngleSharpDocumentHtmlWriterTests"` — **passed: 112, failed: 0, skipped: 0** (91 existing cases and 21 new AngleSharp cases), 281 ms test duration.
- `dotnet build server/StepWise.Server.csproj -m:1 --configuration Release` — **passed, 0 errors, 16 existing unrelated warnings**, 5.22 seconds. No new writer warnings.
- DOM comparison fixtures cover paragraphs, headings, all marks, lists, quotes, code, table cells/spans/widths/block children, alerts, embeds, images, metadata, and literal content. Additional cases verify quotes and markup remain attribute/text values, line-ending encoding, image resolution and placeholders, shared/overlapping marks, unsupported nodes/marks, deterministic writes, and input immutability.
- Inspected the AngleSharp-generated rich output in the existing shared browser preview. It retained rich marks, header/body cell semantics, row/column spans, centered headings, right-aligned paragraphs, and a 300 px resized image in an 800 px container (37.5%). The preview used local fixture assets; the converter performed no fetching.
- Reviewed the final additions and whitespace checks. Active Markdown rendering, schemas, editor controls, importer behavior, and existing HTML output remain unchanged.

The prior GFM/legacy table-code interoperability difference and rich-HTML round-trip limitations still apply. This follow-up adds a DOM-based alternative, not HTML importing or destination-specific sanitization.


## Adoption: AngleSharp as the active HTML writer — 2026-10-05

- Status: Complete.
- User decision: Move forward with the AngleSharp implementation; assess test failures by HTML behavior rather than exact entity spelling.

`MarkdownDocumentSerializer` now uses `AngleSharpDocumentHtmlWriter` for every HTML block, rich inline mark, ambiguous emphasis boundary, resized image, and unresolved-image placeholder. Removed the superseded string-based writer. Markdown link/image destination escaping remains a local platform-based helper in the Markdown renderer; it no longer depends on an HTML writer's string encoder. The public serializer API, Markdig structural rendering, caller-provided resolver, importer, schemas, and editor controls are unchanged.

The initial integration run passed 109 cases and reported three HTML string mismatches. Those mismatches involved quotes in text and angle brackets inside quoted attributes; they did not establish incorrect DOM values or markup. Replaced the affected and related HTML assertions with complete DOM-shape comparisons and Markdig-rendered DOM comparisons. Exact Markdown syntax checks and single-final-newline assertions remain. The dedicated writer tests now use explicit expected HTML fixtures instead of comparing against the removed implementation.

### Adoption validation

- `dotnet test server/StepWise.Server.csproj -m:1 --configuration Debug --filter "FullyQualifiedName~MarkdownDocumentParserTests|FullyQualifiedName~MarkdownDocumentSerializerTests|FullyQualifiedName~AngleSharpDocumentHtmlWriterTests"` — **passed: 112, failed: 0, skipped: 0**, 267 ms test duration.
- `dotnet build server/StepWise.Server.csproj -m:1 --configuration Release` — **passed, 0 errors, 16 existing unrelated warnings**, 3.14 seconds. No new converter warnings.
- Checked that source files no longer reference the removed writer and that the serializer routes all HTML paths to AngleSharp. No selection interface, options, or redundant writer backend remains.
- Rebuilt the temporary preview from the active serializer and inspected it in the browser. Ordered start 3, centered heading, right-aligned paragraph, header rowspan 2, body colspan 2, column-width metadata, and the resized image at 300 px in an 800 px container were preserved. Final whitespace checks passed for tracked and new files.
- Existing GFM/legacy table-code and rich-HTML import limitations remain; choosing AngleSharp does not add HTML import support or destination-specific sanitization.

## Feedback corrections — 2026-10-05

- Status: Complete. Addressed both rendering findings and the marked-group readability feedback.
- Inline HTML now uses a focused AngleSharp `HtmlMarkupFormatter.Text` override to encode Markdown punctuation as character entities. Native HTML encoding still owns text safety, attributes remain native, and complete HTML blocks retain native formatting. This prevents accidental emphasis, code spans, links, images, strike, and automatic links within rich inline marks, ambiguous emphasis, multiline code, and unresolved-image placeholders.
- Trailing hard breaks use HTML `<br>`; interior breaks retain the existing Markdown form. Break-only paragraphs use a complete HTML paragraph because CommonMark classifies a lone `<br>` as an HTML block.
- Extracted local marked-group conversion and a clearly named Markdown eligibility decision with explicit supported-mark handling. No interface, backend selection, or additional renderer framework was introduced.

### Feedback validation

- First ran 13 new rendered-output regression cases against the prior implementation: **13 failed**, reproducing literal-syntax conversion and terminal-break defects. Expectations specify intended HTML independently rather than rendering expected Markdown through the same path.
- Added 16 cases in total, covering rich inline marks, ambiguous bold, multiline code, nested links, pipe tables, placeholders, automatic links/strike, complete HTML blocks, trailing and break-only paragraphs, and breaks inside quotes, lists, and headings. Existing canonical Markdown/reimport tests continue covering interior breaks.
- Verified the installed AngleSharp 1.8.3 formatter API and native text-escaping implementation using `dotnet-inspect`: `Text(ICharacterData)` is virtual and native escaping emits named entities, allowing the specialization to protect Markdown punctuation without altering HTML escaping or attributes.
- `dotnet test server/StepWise.Server.csproj -m:1 --configuration Debug --filter "FullyQualifiedName~MarkdownDocumentParserTests|FullyQualifiedName~MarkdownDocumentSerializerTests|FullyQualifiedName~AngleSharpDocumentHtmlWriterTests"` — **passed: 128, failed: 0, skipped: 0**, 279 ms test duration.
- `dotnet build server/StepWise.Server.csproj -m:1 --configuration Release` — **passed, 0 errors, 16 existing unrelated warnings**, 2.54 seconds.
- Rebuilt the temporary browser preview from the active serializer. Underline, ambiguous bold, and multiline code retained literal punctuation and created no unintended links or emphasis. Both trailing-text and break-only paragraphs retained their paragraph wrappers and one actual `br` each. Existing representative list, table, alignment, and image content remained present.
- Final scope and whitespace review passed. No importer, schema, editor, public API, dependency, or application-integration change was needed. Existing rich-HTML import and GFM/legacy table-code limitations remain.
