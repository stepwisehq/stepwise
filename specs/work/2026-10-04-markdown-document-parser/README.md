# Plan: Markdown to prose documents

## Status

- Started: 2026-10-04.
- Status: Complete; implementation and validation finished on 2026-10-04.
- Scope: Markdig conversion in Documents, README output packaging, and colocated xUnit coverage.
- User decision: Preserve unsupported Markdown structures as readable text while keeping the existing editor schema unchanged.

## Goal

Convert Markdown file contents into a schema-valid StepWise ProseMirror document with a small, readable implementation. Package authored project READMEs beneath `resources/docs/` in server build and publish output. Use one packaged README as a real-document smoke test, with precise conversion assertions in stable inline fixtures.

Favor elegant simplicity: direct model construction, focused recursive methods, and framework primitives. Avoid interfaces, renderer hierarchies, intermediate document models, and speculative extension points.

## Existing architecture and findings

- The [Documents feature](../../../server/src/Documents) owns document services and composition. [DocService](../../../server/src/Documents/DocService.cs) uses the `v0` schema and ProseMirror nodes. The parser should return a model `Node`, not a database `Doc` entity.
- The [application schema](../../../server/lib/schemas/v0.json) defines camel-cased node names such as `bulletList`, `orderedList`, `listItem`, `codeBlock`, `hardBreak`, `swImage`, `tableRow`, `tableHeader`, and `tableCell`. Marks include `bold`, `italic`, `strike`, `code`, and `link`.
- This schema requires `doc` content `top+`, blockquote content `paragraph+`, and list-item content `paragraph (list|paragraph)*`. It has no horizontal-rule node. Tables belong to the `top` group, so they cannot be placed in every block container.
- The same list and blockquote restrictions exist in the [editor extensions](../../../ui/src/editor/extensions/Base.ts). Changing only the server schema would not solve compatibility; neither schema is to change in this scope.
- APIs verified in StepWise.ProseMirror 0.1.14 include `Schema.Node`, `Schema.Text`, `Schema.Mark`, `NodeType.ValidContent`, `Mark.AddToSet`, `Node.Check`, `Node.ToJSON`, `Node.FromJSON`, and `Node.Eq`.
- [Directory.Packages.props](../../../Directory.Packages.props) centrally manages dependencies. Markdig is not currently referenced. Markdig 1.4.0 was verified as the stable package version during planning; its API includes `Markdown.Parse` and explicit pipeline extension methods.
- [StepWise.Server.csproj](../../../server/StepWise.Server.csproj) already copies server resources with `PreserveNewest` for build and publish. It includes colocated `.test.cs` files and xUnit in Debug, excluding those tests from Release.
- The [orchestration README](../../../server/src/Orchestration/README.md) is a strong broad fixture: headings, lists, links, bold, inline code, tables, and a Mermaid fenced block. Its prose should remain free to evolve.

## Implementation phases

### 1. Dependency and parser boundary

1. Add Markdig 1.4.0 to central package versions and an unversioned server `PackageReference`.
2. Add [MarkdownDocumentParser.cs](../../../server/src/Documents/MarkdownDocumentParser.cs) in `StepWise.Documents` with a primary-constructor `Schema` parameter and synchronous `Parse(string markdown)` returning a ProseMirror `Node`.
3. Keep file I/O with the caller: read a file, then parse its contents. The parser does not need a file-provider abstraction, interface, or DI registration for this first use.
4. Use one reusable Markdig pipeline and local recursive block/inline conversion methods. Construct ProseMirror nodes directly, without passing through HTML or constructing an intermediate JSON tree.
5. Enable CommonMark plus pipe tables, strikethrough, and automatic links explicitly. Do not enable all advanced extensions. Enable precise source locations if needed for faithful literal fallback.

Verification: the parser compiles against the actual Markdig and ProseMirror APIs; its public boundary only needs a schema and Markdown text.

### 2. Conversion behavior

Depends on phase 1.

| Markdown | Prose document |
| --- | --- |
| Paragraphs and ATX/Setext headings | Paragraphs and headings with preserved levels |
| Bold, italic, strikethrough, inline code | Corresponding schema marks, including nested combinations |
| Inline links, reference links, automatic links | Link marks preserving destinations |
| Images | `swImage` with source, alt text, and title |
| Bullet and ordered lists | Lists preserving nesting and ordered-list start |
| Blockquotes | Blockquotes containing paragraphs |
| Fenced and indented code | Code blocks preserving whitespace and fence language |
| Pipe tables | Rows, header/body cells, and paragraph content; column alignment on cell paragraphs |
| Soft line breaks | Spaces |
| Hard line breaks | `hardBreak` nodes |

Rules:

- Empty or whitespace-only input returns a document with one empty paragraph, satisfying `top+`. Do not construct empty text nodes.
- Use the schema's mark composition rules through `Mark.AddToSet`; respect mark ordering and exclusions, particularly inline code.
- Preserve meaningful whitespace in code. Mermaid remains a code block with its language attribute; no diagram rendering is needed.
- When a child block is incompatible with its container, preserve it as readable text paragraphs within the supported surrounding structure. This includes code or headings inside lists, rich/nested blockquotes, and tables in restricted containers.
- Keep fallback handling localized. Use actual schema content rules where useful; do not build a general schema-adaptation framework or catch arbitrary exceptions to hide conversion errors.
- Horizontal rules and unhandled syntax retain source text. Raw HTML is literal text. Preserve line boundaries in multiline literal fallback with hard breaks.
- Do not silently discard unsupported user-visible content. Link-reference definitions can be consumed normally by Markdig.
- Relative URLs remain unchanged. No linked-document resolution, image fetching, or asset copying.
- Attributes absent from the schema, such as link titles, are omitted. Use schema defaults for unspecified attributes.
- Keep both server and editor schemas unchanged.

Verification: stable inline fixtures exercise supported mappings, nested mark semantics, empty input, and schema-constrained fallback. Resulting documents pass `Node.Check()`.

### 3. README packaging

Can run in parallel with phases 1–2.

1. Extend the existing content-copy convention in the server project using declarative MSBuild items, `Link`/`TargetPath`, and `CopyToOutputDirectory` / `CopyToPublishDirectory` set to `PreserveNewest`.
2. Include the repository-root README, READMEs directly inside project directories, and feature READMEs beneath the server source tree. Use scoped globs, excluding dependencies and generated output; do not collect work records under `specs/work`.
3. Preserve repository-relative paths beneath `resources/docs/`, preventing collisions between identically named READMEs. For example, the root README becomes `resources/docs/README.md`, and the orchestration README becomes `resources/docs/server/src/Orchestration/README.md`.
4. Keep files at their source locations. Do not duplicate source fixtures, add a custom copy script, or introduce a solution-wide build target for this server-owned requirement.
5. Explicitly copy the existing `lib/schemas/v0.json` to server build output so tests can load the real schema from `AppContext.BaseDirectory`. Use `Content Update` because the Web SDK already includes JSON as content; retain its existing publish behavior.

Verification: inspect evaluated/output items for duplicate destinations, confirm source-relative layout in build and publish output, and ensure work records and dependency READMEs are absent.

### 4. Colocated xUnit tests

Depends on phases 2–3.

Add [MarkdownDocumentParser.test.cs](../../../server/src/Documents/MarkdownDocumentParser.test.cs), using class name `MarkdownDocumentParserTests` and behavior-focused test names.

Load the real application schema directly by deserializing `SchemaSpec` with `ProseJson.JsonOptions`, then constructing `Schema`. Do not initialize the V8-backed prose service, start the server, or require a database. Existing generic ProseMirror test-builder schemas may use different node names; they are not a substitute for the application schema.

Stable inline fixtures:

- Cover paragraphs/headings, nested formatting, links/reference links, images, and soft/hard breaks in small representative fixtures.
- Cover ordered-list start, nested lists, blockquotes, code whitespace/language, and table header/body/alignment behavior.
- Cover empty/whitespace input and unsupported structures inside restricted containers, with explicit assertions that their text survives.
- Compare expected serialized shapes using `JsonSerializer.SerializeToNode` and `JsonNode.DeepEquals`, accounting for schema defaults. Use `ITestOutputHelper` for useful mismatch output.
- Validate representative outputs with `Node.Check()`; keep fixture helpers small and local.

Real README smoke test:

1. Read the packaged orchestration README using `AppContext.BaseDirectory`, not a repository-relative current-directory lookup or source-tree fallback.
2. Parse it using the application schema.
3. Assert a document root and meaningful nonempty text, then call `Node.Check()` for recursive schema validation.
4. Serialize and reconstruct through the existing ProseMirror JSON APIs, then assert document equality and validity.
5. Do not assert exact wording, heading/node counts, or a complete README snapshot. Precise behavior is covered by the stable inline fixtures, so normal documentation edits should not require test updates.

### 5. Validation and completion

Depends on all preceding phases.

- Run `dotnet test server/StepWise.Server.csproj -m:1 --configuration Debug --filter MarkdownDocumentParserTests`.
- Confirm the smoke test reads the copied README and schema from build output, with no source-tree fallback.
- Run `dotnet publish server/StepWise.Server.csproj -m:1 --configuration Release` and inspect the documentation tree in publish output. This invokes the existing UI build; the referenced prose project also has a pnpm build step. Use pnpm for package management.
- Inspect the final diff for unnecessary abstractions, duplicated conversion branches, schema changes, and unrelated edits.
- Record actual commands, results, and any limitations in this work record. Mark complete only when implementation and validation are complete, and add a short `retro.md` with lessons and suggested follow-ups.

## Critical files

- [Directory.Packages.props](../../../Directory.Packages.props) — central Markdig version.
- [StepWise.Server.csproj](../../../server/StepWise.Server.csproj) — dependency, README content items, schema output metadata.
- [MarkdownDocumentParser.cs](../../../server/src/Documents/MarkdownDocumentParser.cs) — new parser.
- [MarkdownDocumentParser.test.cs](../../../server/src/Documents/MarkdownDocumentParser.test.cs) — new colocated tests.
- [v0.json](../../../server/lib/schemas/v0.json) — existing authoritative schema, reused unchanged.
- [orchestration README](../../../server/src/Orchestration/README.md) — existing smoke-test input, reused unchanged.
- [SemanticChunker.test.cs](../../../server/src/Search/SemanticChunker.test.cs) — nearby behavior-focused test style.

## Scope boundaries

Included: Markdown-to-prose conversion, output packaging, precise unit fixtures, and a resilient packaged-README smoke test.

Excluded: import endpoints, persistence, UI/editor/schema changes, HTML interpretation, diagram rendering, asset downloading or copying, Markdown export, generic schema support, unrelated refactoring, and publishing documentation as web content. No commit, push, or pull request is requested.

## Implementation results

All five phases are complete.

- Added centrally versioned Markdig 1.4.0 and [MarkdownDocumentParser](../../../server/src/Documents/MarkdownDocumentParser.cs). Its synchronous boundary accepts a schema and Markdown contents and returns a ProseMirror model node. File access stays with the caller; there is no service registration, intermediate model, HTML conversion, or renderer hierarchy.
- Enabled only pipe tables, strikethrough, automatic links, and precise source locations beyond CommonMark. Supported nodes and marks are built directly through the application schema. Content matching preserves incompatible children as source-text paragraphs within their surrounding list or blockquote; multiline fallback uses hard breaks.
- Preserved code whitespace, including trailing line endings and CRLF, and fenced language names. Images retain plain alt text and titles; links retain relative destinations and schema defaults, omitting unsupported title attributes.
- Added one local text-coalescing helper because StepWise.ProseMirror 0.1.14 loses earlier text when normalizing three or more adjacent text nodes. Stable fixtures exercise this through soft breaks, entities, escaped punctuation, and inline HTML. No dependency upgrade or upstream library edit was needed.
- Extended [server content items](../../../server/StepWise.Server.csproj) to package authored READMEs at repository-relative paths under `resources/docs/`, and copy the authoritative schema to build output. Existing publish behavior is retained.
- Added [colocated xUnit coverage](../../../server/src/Documents/MarkdownDocumentParser.test.cs) with 31 passing cases. Exact JSON-shape fixtures cover supported mappings, nested image descriptions, mark order/exclusions, empty input, code whitespace, table alignment, and fallback. Every fixture validates recursively through `Node.Check()`. The packaged orchestration README smoke test checks meaningful content and JSON round-trip equality without fixing its wording, structure, or node counts.

### Validation

| Command or check | Result |
| --- | --- |
| `dotnet build server/StepWise.Server.csproj -m:1 --configuration Debug --nologo` | Passed; 0 errors. Existing warnings in unrelated code remain. |
| `dotnet test server/StepWise.Server.csproj -m:1 --configuration Debug --filter MarkdownDocumentParserTests` | Passed: 31 tests, 0 failed, 0 skipped, after addressing review feedback. Includes the real README smoke test and recursive schema validation. |
| `dotnet msbuild server/StepWise.Server.csproj -m:1 -getItem:Content` | Confirmed `PreserveNewest` metadata on documentation for build and publish, and on the schema for build. |
| `dotnet msbuild server/StepWise.Server.csproj -m:1 -target:AssignTargetPaths -getItem:ContentWithTargetPath` | Confirmed six unique documentation destinations. Python assertions verified exact byte equality between source and Debug output, absence of excluded documentation, and the schema copy. |
| `dotnet publish server/StepWise.Server.csproj -m:1 --configuration Release` | Passed; includes the existing pnpm install/build target for the UI. The prose TypeScript target was already current. |
| Publish output inspection with Python assertions | Confirmed exactly the same six READMEs, byte-identical to source, under `server/bin/Release/net10.0/linux-x64/publish/resources/docs/`; schema and built UI assets also present. No work records, dependency READMEs, or generated documentation in the documentation tree. |
| `dotnet msbuild server/StepWise.Server.csproj -m:1 -property:Configuration=Release -getItem:Compile` | Confirmed the parser is compiled and all `.test.cs` files are excluded in Release. |
| Final diff review and `git diff --check` | Passed. Both schemas and the smoke-test source README are unchanged; changes stay within the planned dependency, packaging, parser, tests, and work record. |

The six packaged destinations are:

- `resources/docs/README.md`
- `resources/docs/docker-zoo/README.md`
- `resources/docs/prose/README.md`
- `resources/docs/StepWise.Playwright/README.md`
- `resources/docs/ui/README.md`
- `resources/docs/server/src/Orchestration/README.md`

The tests load both schema and README solely from `AppContext.BaseDirectory`, without a source-tree fallback, database, server startup, or V8 initialization. The alignment fixture includes a paragraph after its table to verify table conversion does not alter shared schema defaults.

Release publishing reports existing nullable/obsolete API warnings, a Node `url.parse()` deprecation warning, and UI chunk-size/sourcemap warnings. These do not prevent validation and are outside this change's scope.

### Review feedback

- Addressed the review finding that nested image descriptions disappeared from outer alt text. Flattening now reads a nested image node's `alt` attribute rather than its empty `TextContent`.
- Added exact fixtures for `![outer ![inner](in.png) label](out.png)` and deeper nesting with bold, inline code, and an entity. They validate the complete resulting image shape against the unchanged application schema.
- Reran the parser tests: all 31 cases passed. Release publishing was rerun after the parser correction.

### Remaining limitations

- Conversion targets the existing StepWise schema. Restricted containers intentionally preserve incompatible structures as literal Markdown paragraphs, including source markers; they do not retain those structures as editor nodes.
- Raw HTML remains literal text, horizontal rules retain their source syntax, and Mermaid remains code. Unenabled Markdown extensions are not interpreted.
- Relative URLs remain unchanged; there is no document resolution, asset fetching/copying, import endpoint, persistence integration, or Markdown export.
- Local text coalescing remains necessary for the current ProseMirror package; review it when that dependency changes.

Lessons and suggested follow-ups are recorded in [retro.md](retro.md). No commit, push, or pull request was created.
