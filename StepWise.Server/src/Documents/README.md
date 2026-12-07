# Documents

[DocumentSchemas](DocumentSchemas.cs) loads the application schemas from `lib/schemas` beneath the host content root. Document reconstruction, transformations, and collaboration use the managed `StepWise.ProseMirror` package. Schema access does not initialize JavaScript or a V8 runtime.

[DocMaterial and ICommit](DocumentContracts.cs) are the Documents feature's JSON transport contracts: a named schema, version, base document, and commits with raw ProseMirror steps. They preserve the editor and SignalR payloads while the managed package uses its own typed nodes and steps internally.

The application schema must stay compatible with the [editor extensions](../../../StepWise.UI/src/editor/extensions/Base.ts). The separate [StepWise.Prose project](../../../StepWise.Prose/) remains available as reference and for possible future V8 use; the application does not depend on it.

## Markdown conversion

Markdown import and export meet at the same schema-valid document model. Code blocks retain their source and language; syntax highlighting and Mermaid previews are editor-only views, not saved document content.

```mermaid
flowchart TD
    Markdown[Markdown source] --> Parser[MarkdownDocumentParser]
    Parser --> Document[Schema-valid ProseMirror document]
    Document --> Editor[React and Tiptap editor]
    Editor -->|Document edits| Document
    Editor -->|Mermaid code block| Preview[Local diagram preview]
    Document --> Serializer[MarkdownDocumentSerializer]
    Serializer --> Output[Markdown output]
    Serializer -->|Rich content fallback| Html[AngleSharpDocumentHtmlWriter]
    Html --> Output
```

[MarkdownDocumentParser](MarkdownDocumentParser.cs) imports Markdown into the application ProseMirror schema. It supports CommonMark blocks, pipe tables, strike, and automatic links. Unsupported Markdown and HTML remain literal text; the parser does not import rich HTML as editor nodes.

[MarkdownDocumentSerializer](MarkdownDocumentSerializer.cs) is its standalone companion:

```csharp
var markdown = new MarkdownDocumentSerializer().Serialize(document, resolveImageUrl);
```

`document` is a schema-valid `StepWise.Prose.Model.Node` with type `doc`. The optional `Func<string, string?>` resolves uploaded-image IDs. A resolved URL takes precedence over `src`; an unresolved ID falls back to explicit `src`, then to a readable HTML placeholder containing the ID and alt text. Relative URLs are preserved. The converter does not fetch assets or depend on HTTP, DI, storage, or application services.

The serializer builds one Markdig syntax tree and renders it once through `NormalizeRenderer`, with its built-in pipe-table renderer. Local adjustments handle escaping arbitrary editor text, link/image destinations and titles, code-span spacing, and HTML-block separation. Shared marks and links wrap adjacent nodes together.

## Output rules

- Paragraphs, ATX headings, quotes, nested lists, decimal ordered starts, hard breaks, bold, italic, strike, code spans, fenced code, links with optional titles, and ordinary images use Markdown. Alphabetic and Roman ordered-list types use HTML to retain their numbering.
- Trailing hard breaks use `<br>` because a Markdown backslash break needs following content. Break-only paragraphs use a complete HTML paragraph to preserve their structure.
- Rectangular tables with a complete header row, body cells, one paragraph per cell, no spans or explicit widths, no hard breaks, and consistent left/center/right column alignment use pipe tables. Rich inline HTML marks may appear in these cells.
- Table column alignment comes from an explicit paragraph alignment first, then the cell alignment. Unspecified alignment remains unspecified; Markdown import stores column alignment on cells.
- Other tables use HTML, retaining actual `th`/`td` cells, spans, child blocks, and cell widths and alignment. Explicit paragraph alignment, including left, overrides inherited cell alignment. `data-colwidth` retains individual column sizes; the cell's CSS width is their total in pixels.
- Underline, superscript, subscript, highlight, non-default paragraph/heading alignment, resized images, and ambiguous emphasis boundaries use HTML. Entire HTML blocks also render their descendants as HTML.
- Alerts use a blockquote with a visible type label. Embeds use an iframe followed by a source link.
- Text and attributes are encoded. Only deliberately supported HTML elements and attributes are emitted; arbitrary editor attributes and application-only link attributes are omitted.
- Invisible metadata is omitted. Workflow steps and unknown nodes or marks throw `NotSupportedException` rather than silently losing content.

Line endings become LF. Empty output is `""`; nonempty output ends with one newline. Extra empty paragraphs are omitted. Code blocks preserve whitespace apart from LF normalization and the content newline required before a closing fence. Fence lengths account for delimiters inside code. Multiline inline code uses HTML.

## Interoperability and limits

Markdown fixtures are checked by reimporting them through the existing parser, validating with `Node.Check()`, and comparing complete documents. This verifies the supported subset, not universal editor-state fidelity or original Markdown formatting.

One dependency difference is explicit: GFM requires `\|` inside table code spans. The serializer emits that portable form, but the existing parser uses Markdig's legacy pipe-table mode, which retains the backslash in the imported code text. Tests cover the correct GFM rendering and the legacy parser result. Ordinary table pipes, links, and image titles reimport without this difference.

HTML-rich output does **not** round-trip as rich nodes through this parser. This includes whitespace or overlapping emphasis that needs an HTML boundary fallback. A destination may remove styles, iframes, or table attributes, and its styles determine the final appearance. The serializer provides no export endpoint, editor integration, persistence, or HTML sanitization policy for a publishing destination.

## HTML rendering with AngleSharp

[AngleSharpDocumentHtmlWriter](AngleSharpDocumentHtmlWriter.cs) provides the serializer's HTML fallbacks. It builds a DOM from elements, text nodes, and attributes, then serializes the completed subtree once. Each write owns and disposes a fresh document. Mark grouping, mark tags, image-source resolution, and column-width values follow the same policies as the Markdown path. No resource loader or asset fetching is involved.

AngleSharp handles HTML escaping. Inline fallbacks use a small `HtmlMarkupFormatter` specialization that additionally encodes Markdown punctuation in text as character entities: Markdown still parses between inline HTML tags. Complete HTML blocks use native formatting, and attribute formatting stays native in both contexts. A final LF-to-entity conversion keeps embedded text and attribute newlines from breaking Markdown HTML blocks. Tests compare complete parsed DOM shapes and rendered HTML values, allowing equivalent entity spellings and attribute serialization. Regression cases compare rendered Markdown directly with independently specified expected HTML. Exact Markdown checks retain syntax and newline conventions. The original string-based HTML writer has been removed.

The serializer API and rich-HTML round-trip limitations are unchanged.
