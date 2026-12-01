# StepWise.Prose dependency research

Status: cleanup complete; validation and independent reviews passed. Three GPT-6.1 Sol sub-agents researched and implemented separate portions of the cleanup. Two independently reviewed changes they did not author. The user authorized the cleanup and explicitly requested retaining the local project for reference and future V8 services.

Baseline: `5e5029c5641996b11a1dfa65767cd6a404fa55ac`.

## Conclusion

The application appropriately uses the remote StepWise.ProseMirror package for document modeling, transformation, collaboration, and validation. Most `StepWise.Prose.*` namespaces belong to that package, despite their names. The local StepWise.Prose project is an obsolete runtime dependency retained for a small schema registry and JSON transport contracts. Retiring that active dependency makes sense; replacing the application's document-processing features does not.

## Implemented cleanup

- Added Documents-owned [DocumentSchemas](../../../StepWise.Server/src/Documents/DocumentSchemas.cs), loading named managed schemas from the host content root, and [DocumentContracts](../../../StepWise.Server/src/Documents/DocumentContracts.cs), preserving the live JSON wire shapes.
- Updated document services, entities, hub contracts, and semantic tests. Removed the unused hub wrapper injection. Existing managed collaboration, replay, snapshot, and publication algorithms are unchanged.
- Removed the legacy project from the server reference, solution, pnpm workspace/root lockfile, and CI prebuild. Kept the direct remote package reference at 0.1.14.
- Retained every original local project code, schema, project, package, and lockfile. Only its [README](../../../StepWise.Prose/README.md) changed, documenting its role and opt-in commands.
- Added managed schema-loading and JSON-contract regression tests, and expanded live OpenAPI integration coverage for the relocated types.

## Independent reviews

- Runtime implementation author reviewed the build/configuration work: no actionable findings. Verified original retained project files were unchanged and removal was consistent across solution, server, workspace, lockfile, and CI.
- Build/configuration author reviewed runtime and test work: no correctness findings. A stale documentation link was identified and corrected before final validation.

## Validation

Clean Debug solution tests passed: 417 passed and 3 existing skips (237 server, 166 integration, 14 core). This includes live OpenAPI, SignalR authorization/collaboration, document publication, and semantic indexing coverage. Frontend tests passed: 118 passed and 1 existing skip. Frozen pnpm install and generated API consistency checks passed (17 generated files). Clean Release publish passed, including the UI production build, without a legacy bundle prebuild. Published dependencies and files contain no local prose assembly or ClearScript runtime. The published v0 schema is byte-for-byte identical to the source and baseline commit. Original schema and editor extension files are unchanged. Restored server and integration-test dependency graphs contain neither the local project nor ClearScript packages. The generated API check uses the checked-in snapshot; the live OpenAPI integration assertions separately verify server contract shapes.

The preserved legacy project's opt-in commands were reviewed but not executed. Browser editing was not separately exercised; existing SignalR integration coverage validates the server protocol.

Validation commands: `dotnet restore StepWise.sln -m:1`; `dotnet clean StepWise.sln -m:1 --configuration Debug`; `dotnet test StepWise.sln -m:1 --configuration Debug --no-restore`; `pnpm install --frozen-lockfile`; `pnpm --dir StepWise.UI api:check`; `pnpm --dir StepWise.UI test:run`; Release-specific restore, clean, and publish of the server with `-m:1`. Release restore must precede clean because that configuration adds the linux-x64 runtime target. Existing compiler/dependency advisories and UI build warnings remain. No test failures or outstanding review findings remain.

## Research snapshot: what belongs where

| Responsibility | Current owner | Assessment |
| --- | --- | --- |
| Nodes, schemas, JSON model serialization, transforms, collaboration, test builders | Remote StepWise.ProseMirror | Appropriate; retain |
| Schema files and schema lookup | Application files, loaded through local V8 wrapper | Keep application schema ownership; disconnect lookup from V8 |
| JSON document material and commit contracts | Local StepWise.Prose | Still needed at transport/storage boundaries; relocate live contracts into Documents if retiring the reference |
| V8, embedded JS, JS snapshot/commit functions | Local StepWise.Prose | No active production callers found for editing functions; runtime initialization remains |
| Markdown/HTML conversion, workflow compilation, search indexing, publication metadata | Application features using remote model | Appropriate application behavior; retain |

Both dependencies are explicit in the [server project](../../../StepWise.Server/StepWise.Server.csproj): remote version 0.1.14 and local project reference. The [local project](../../../StepWise.Prose/StepWise.Prose.csproj) itself references remote version 0.1.1. Namespace searches alone cannot distinguish their ownership.

Git history supports this division: commit `dfb62710715845ddba70688a772ef1bca9c91488`, “Use published StepWise.Prose” (July 2023), extracted the general C# implementation and removed its local model/transform/collaboration/schema/builder sources.

## Remaining local dependency

- [DocumentsFeature](../../../StepWise.Server/src/Documents/DocumentsFeature.cs) configures the schema directory and registers the local wrapper singleton.
- [DocService](../../../StepWise.Server/src/Documents/DocService.cs) reads the wrapper's schema dictionary for snapshots, schema requests, and commits. Its editing path already calls the remote `Collab.ApplyCommit` implementation.
- [DocHub](../../../StepWise.Server/src/Documents/DocHub.cs) injects and stores the wrapper without using it.
- The local [DocMaterial and ICommit contracts](../../../StepWise.Prose/Prose.cs) remain used by document material responses, hub messages, and [DocCommit](../../../StepWise.Server/src/Documents/Doc.cs).
- [Semantic integration tests](../../../StepWise.Server.Tests/src/Integration/SemanticIndexing.test.cs) obtain schemas through the wrapper; [hub authorization tests](../../../StepWise.Server.Tests/src/Integration/DocHubAuthorization.test.cs) construct its document material contract.

No active application calls to the wrapper's MapCommit, Snapshot, or Echo were found. RegisterSchema is invoked during wrapper initialization. The constructor still creates V8, requires an embedded bundle, executes JavaScript, and registers schemas in both runtimes before callers can access the managed schemas.

This costs build/runtime complexity today. The [CI workflow](../../../.github/workflows/build.yaml) explicitly prebuilds the legacy bundle. [Earlier research](../2026-10-02-ci-cd-build-failures-research/README.md) documented cold-build failures when that bundle was missing. Those failures were not reproduced in this investigation. The entire local [test source](../../../StepWise.Prose/Prose.Test.cs) is commented out.

## Remote capabilities and compatibility

Inspection of installed 0.1.14 metadata, APIs, and [matching collaboration source](https://github.com/stepwisehq/prosemirror-dotnet/blob/fd2bdf5f05f123203c19608d3660f6378c87ef90/src/Collab/Collab.cs) confirms managed node/schema construction, JSON conversion, validation, text/traversal APIs, transforms, and commit rebasing/application. The package has no ClearScript dependency and does not provide the local ProseMirror/ProseOptions service types.

The package's DocMaterial and ICommit are not replacements for the transport contracts: they use typed Node and Step objects, while the local contracts use JsonElement and include a schema name on document material. Preserve the existing JSON shape and application version semantics rather than exposing package objects directly through the hub/API. The [OpenAPI transformer](../../../StepWise.Server/src/Api/OpenApi/OpenApiTransformers.cs) also recognizes the ICommit schema name.

The authoritative [v0 schema](../../../StepWise.Server/lib/schemas/v0.json) includes application nodes and Tiptap-style names. The local [embedded basic schema](../../../StepWise.Prose/lib/schema.json) is a generic test schema, not a replacement. Keep v0 aligned with [editor declarations](../../../StepWise.UI/src/editor/extensions/Base.ts). Existing [parser tests](../../../StepWise.Server/src/Documents/MarkdownDocumentParser.test.cs) already construct the application schema directly with SchemaSpec and ProseJson, without initializing V8.

Do not mix retirement with a package upgrade. The [Markdown parser](../../../StepWise.Server/src/Documents/MarkdownDocumentParser.cs) contains a documented text-coalescing workaround for 0.1.14. Its continued need is a separate upstream-version question.

## Uses that make sense

- [Doc](../../../StepWise.Server/src/Documents/Doc.cs) reconstructs persisted documents with remote steps/transforms and adds application snapshot/publication/contributor metadata.
- [PageService](../../../StepWise.Server/src/Pages/PageService.cs) compiles custom workflow nodes into application workflow specifications.
- [PageSearchService](../../../StepWise.Server/src/Search/PageSearchService.cs) and [SemanticChunker](../../../StepWise.Server/src/Search/SemanticChunker.cs) use document text and structural positions for search.
- [Documentation initialization](../../../StepWise.Server/src/Pages/DocumentationInitialization.cs) and [MarkdownDocumentParser](../../../StepWise.Server/src/Documents/MarkdownDocumentParser.cs) import content into the application schema.
- [PageReadTool](../../../StepWise.Server/src/Pages/Mcp/PageReadTool.cs), [MarkdownDocumentSerializer](../../../StepWise.Server/src/Documents/MarkdownDocumentSerializer.cs), and [AngleSharpDocumentHtmlWriter](../../../StepWise.Server/src/Documents/AngleSharpDocumentHtmlWriter.cs) provide application projections and output behavior.

These consumers do not establish a need for the local V8 runtime. Moving them to raw JSON or hiding all remote model access behind a new abstraction would add complexity without solving the identified problem.

## Original cleanup plan (now implemented)

1. Register a small application-owned managed schema provider in Documents using the existing v0 schema and ProseJson deserialization. Preserve named lookup where current callers need it.
2. Move only live JSON contracts into Documents, preserving serialization and generated API shapes. Remove the unused hub wrapper dependency.
3. Update schema consumers and tests, then remove the active server project reference and legacy-specific build/workspace participation. Preserve the old project as archived/reference source if desired; removal from the active solution avoids continuing its builds.
4. Keep existing managed collaboration, replay, snapshot versioning, and domain processing behavior unchanged. This is dependency cleanup, not an algorithm migration.

Validation planned for the cleanup: existing document collaboration and authorization integration tests; snapshot/publication/version behavior; semantic indexing and Markdown/HTML tests; hub JSON/OpenAPI/generated-client compatibility; clean Debug build/tests and Release publish with no legacy bundle. Check that V8 is absent from the resulting application dependency graph. Browser collaborative editing should confirm the unchanged server/browser contract.

The earlier CI work explicitly withdrew a migration and preserved the archived project. The current user request authorizes retiring the active dependency while preserving the source. The historical withdrawal is retained as context, not as a deletion instruction.

## Research methods and limits

Evidence consists of repository call-site tracing, local source/configuration/history, installed package inspection, and exact-version upstream source. The initial research did not run application tests or runtime experiments. Implementation validation is recorded above; production-document equivalence was not independently tested. Recommendations target the referenced 0.1.14 package, not an assumed newer release. The three agents agreed on the dependency boundary; the coordinating review confirmed current call sites and the distinction between unused legacy algorithms and active managed behavior.

Lessons and follow-ups: [retro.md](retro.md).
