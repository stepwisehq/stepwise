# MVP: README documentation workspace

- Status: Complete; focused integration tests and Development browser smoke check passed.
- Start date: 2026-10-04.
- Scope: Development-only, one-time import of packaged READMEs into published document pages.
- Implementation and browser smoke check completed on 2026-10-04. No commit or PR created.

## Goal and agreed decisions

On the first eligible Development startup after this feature lands, create a **Documentation** workspace in the existing **Development** organization. Convert every bundled README into an editable document page and publish it through the existing publication and search flow.

Keep this aggressively lean. The user selected development-only provisioning and immediate publication, then explicitly reduced testing to two integration tests that remain resilient to documentation changes.

- Reuse `DevelopmentAuthentication.IsAvailable`: Debug builds running in Development only.
- Run after development users have been provisioned, including on existing development databases.
- Use workspace key `documentation` and display name `Documentation`; do not change the default workspace.
- The workspace's existence is the completion marker. If it exists, skip the whole import before reading files. Do not use the global database initialization flag.
- Attribute authorship and publication to the existing Developer persona.
- Read recursively from `Path.Combine(AppContext.BaseDirectory, "resources", "docs")`; never fall back to the source checkout.
- Import one top-level, non-runbook page per packaged `README.md`. Discover files dynamically; do not hard-code filenames or counts.
- Order the repository-root README first, followed by the remaining repository-relative paths in ordinal order.
- Use the first top-level heading node's plain text as the title, falling back to the containing directory name; use `StepWise` for a headingless repository-root README. Retain the heading in the document body.
- Persist workspace creation, documents, publications, and search indexes in one transaction. On failure, roll back and let startup fail; a later startup retries.
- Missing or empty packaged documentation is an initialization error and must not leave a completion marker.
- Reuse normal publication indexing, including embeddings when semantic search is enabled. That means the configured embedding service must be available for the initial import.
- Existing page edits and deletions remain untouched on later startups. Newly bundled READMEs are not automatically added after the first import.

## Implementation

### 1. Extend the existing services

These two small changes can be implemented in parallel.

1. In [DocService.CreateDoc](../../../server/src/Documents/DocService.cs), accept optional initial ProseMirror document content and serialize it into the version-zero snapshot. Preserve the existing empty-document default for current callers. Use the existing `ToJSON().ToJsonElement()` serialization convention.
2. In [PageService.Publish](../../../server/src/Pages/PageService.cs), replace unconditional transaction creation with [UseExistingOrNewTransaction](../../../core/StepWise.Core/Data/DatabaseFacadeExtensions.cs). Commit only a transaction owned by this call. `DocService.CaptureSnapshot` and `PageSearchService.IndexAsync` already follow this convention. Preserve standalone publication behavior.

Do not introduce a general import framework or refactor page creation across the application.

### 2. Add the documentation initializer

Depends on step 1.

Add `server/src/Pages/DevelopmentDocumentationInitialization.cs`, keeping a startup extension and its small scoped provisioner together.

1. The startup extension checks `DevelopmentAuthentication.IsAvailable` before resolving the provisioner and creates a DI scope.
2. The provisioner looks up the existing Development organization using `DevelopmentAuthentication.OrganizationKey` and the existing Developer persona. Reuse the persona definition instead of copying its GUID.
3. If that organization's `documentation` workspace already exists, return immediately.
4. Discover and read packaged READMEs. Obtain schema `v0` from `DocService.GetSchemaAsync`, construct the existing [MarkdownDocumentParser](../../../server/src/Documents/MarkdownDocumentParser.cs), and convert the files. Derive titles from parsed nodes, including support for Setext headings already handled by the parser.
5. Begin the import transaction and create the workspace with its own `PageContainer`; save it to obtain its ID.
6. For each converted file, create the initial document through `DocService.CreateDoc` and construct a document page following [PagesController.Create](../../../server/src/Pages/Controller.cs): correct organization/workspace/author, no parent or workflow, its own `ItemContainer`, and the workspace's page container as `RankContainerId`.
7. Use [NextRankAsync](../../../server/src/Data/Extensions/Rankable.cs) and save each page before creating the next, so rank allocation sees preceding pages.
8. Publish each page with `PageService.Publish` and the Developer actor ID. Do not hand-build publication or search records.
9. Commit the outer transaction and emit one structured completion log using the existing `[LoggerMessage]` pattern, including workspace ID and imported count.

This is a local development startup experiment; no distributed initialization coordinator is in scope. Existing workspace uniqueness constraints remain in force.

### 3. Wire startup

Depends on step 2.

- Register the scoped provisioner in [PagesFeature.AddStepWisePages](../../../server/src/Pages/PagesFeature.cs).
- Add the explicit initialization call immediately after `InitializeDevelopmentUsersAsync` in [ApplicationInitialization.InitializeApplicationAsync](../../../server/src/Startup/ApplicationInitialization.cs).
- Follow [server feature conventions](../../server-feature-conventions.md): Pages owns registration, and the startup composition explicitly controls ordering.
- Reuse the existing packaging in [StepWise.Server.csproj](../../../server/StepWise.Server.csproj); no packaging change is expected.
- Do not move this into `DatabaseInitializer.FirstRun`, which executes before development users exist and has already completed on existing databases.

### 4. Focused verification

Depends on steps 1–3. Add only two focused PostgreSQL integration tests in `test/src/Integration/DevelopmentDocumentation.test.cs`, following the existing [integration factory](../../../test/src/Integration/WebApplicationFactory.cs) and [workspace integration tests](../../../test/src/Integration/Workspaces.test.cs).

**Import works**

- Discover packaged READMEs dynamically and verify the resulting workspace contains one published document page per discovered file.
- Verify persisted document content is schema-valid and that each page has a publication and search index entry in the correct organization/workspace.
- Avoid assumptions about a particular README having text: an empty README should still produce a valid document and page.
- No fixed page counts, filenames, titles, excerpts, heading counts, ordering snapshots, or full-document JSON snapshots.
- Do not compare the entire imported document against output produced by rerunning the same converter inside the test.

**Import runs once**

- Import, edit the persisted content of one resulting page using the existing document-editing path, and rerun initialization.
- Verify page IDs and publication counts remain unchanged, and the edit survives.
- Select the page dynamically. Assertions may use the test's own edit text, but must not depend on authored README wording.

The existing [MarkdownDocumentParser tests](../../../server/src/Documents/MarkdownDocumentParser.test.cs) already cover conversion details with stable inline Markdown fixtures. Do not duplicate those tests or add separate environment, transaction, embedding, or authorization test suites for this MVP. Do not broaden to the earlier proposed regression matrix without a concrete failure or concern.

Run `dotnet test test/StepWise.Server.Test.csproj -m:1 --configuration Debug --filter DevelopmentDocumentationTests` (use that class name for the new tests). The existing harness provisions PostgreSQL; reuse it rather than mocking EF Core or adding another harness.

Manual check: start the app in Development, sign in as Developer, select Documentation, open a couple of pages, and search for a phrase from their current content. Record any environment limitation honestly. No new browser automation is required.

## Scope boundaries and limitations

Included: one automatic development-only import, published editable document pages, existing search indexing, atomic persistence, and restart idempotency through workspace existence.

Excluded: migrations, import tracking tables, source hashes, synchronization or refresh, reimport controls, configurable destination selection, upload endpoints, onboarding UI, nested folder/page hierarchy, new authorization rules, production seeding, and parser enhancements.

Relative links and image paths remain as converted. Repository-relative destinations may not work in the application; link rewriting and asset import are separate follow-ups.

The reserved workspace key is deliberately a coarse completion marker. An existing workspace with that key is left untouched even if empty. Removing the workspace outside the application permits a new import on a subsequent startup; this is not a supported reimport workflow.

## Files expected to change

- [DocService.cs](../../../server/src/Documents/DocService.cs): optional initial content.
- [PageService.cs](../../../server/src/Pages/PageService.cs): join an existing transaction during publication.
- `server/src/Pages/DevelopmentDocumentationInitialization.cs`: new startup extension and provisioner.
- [PagesFeature.cs](../../../server/src/Pages/PagesFeature.cs): scoped registration.
- [ApplicationInitialization.cs](../../../server/src/Startup/ApplicationInitialization.cs): ordered startup call.
- `test/src/Integration/DevelopmentDocumentation.test.cs`: two resilient integration tests.
- This work record: update status, validation, and review outcomes during implementation; add `retro.md` for actual lessons and suggested follow-ups when complete.

## Completion criteria

- First eligible startup creates the Documentation workspace with one published page per packaged README.
- Subsequent startups preserve user content and create no duplicate pages or publications.
- Documentation can evolve without changing test expectations.
- The two focused tests pass, and the manual check is recorded or an execution blocker is documented.
- Implementation remains within the scope above; no unrelated cleanup.

## Validation and reviews

### Implementation results

All four implementation phases are complete. Document creation accepts optional initial content while retaining the empty-document default. Publication joins an existing transaction and commits only one it owns. The Pages-owned provisioner runs immediately after development-user provisioning, skips an existing destination before reading bundled READMEs, and uses normal publication and indexing inside one import transaction. Packaging is unchanged.

Added exactly the two agreed PostgreSQL integration tests in [DevelopmentDocumentation.test.cs](../../../test/src/Integration/DevelopmentDocumentation.test.cs). The import test discovers the packaged files at runtime and checks document validity, publication references, authorship, and index scope. The restart test edits a dynamically selected document through `DocService.Commit`, disposes the host, and starts a new Development host against the same database; it checks persisted page IDs, publication counts, and the test's own edit text. Neither test fixes README counts, filenames, titles, excerpts, or document snapshots, or reruns the converter to build expected content.

### Focused validation

- `dotnet test test/StepWise.Server.Test.csproj -m:1 --configuration Debug --filter DevelopmentDocumentationTests`: final run passed, 2 tests, 0 failures, 0 skipped; reported test duration 1 second.
- The first clean-checkout run failed before importing because the existing Prose build generated its JavaScript bundle after MSBuild collected embedded resources (`Source not found!!`). Repeating the same command after bundle generation passed. No unrelated build changes were made.
- `git diff --check`: passed.
- Reviewed startup ordering, the development guard, root-first ordinal file discovery, parsed-heading titles and directory fallbacks, sequential rank allocation, outer transaction ownership, and reuse of normal publication/indexing. No out-of-scope infrastructure or additional tests were added.

### Development browser smoke check

Started the validation-owned stack with `aspire start --isolated --no-build --non-interactive --apphost StepWise.AppHost/StepWise.AppHost.csproj`, supplying disposable PostgreSQL parameters and `Search:SemanticEnabled=false`. Waited for the UI through Aspire and discovered its public endpoint from `aspire describe`.

The integrated browser tool could not open the local endpoint, so the smoke check used the repository's installed Playwright Chromium tooling without adding browser test files. Signed in through the Developer login UI, confirmed Default remained the default workspace and Documentation was separate, navigated to Documentation, opened two dynamically selected imported pages, and confirmed rendered content and editable mode. Searching through the UI with a phrase taken from the opened page's current body returned HTTP 200 and included that page in the visible results. Stopped the validation-owned Aspire stack afterward.

### Validation limits

- The existing UI has no workspace selector; Documentation was accessed through its workspace URL obtained from the workspace API. Adding workspace navigation is outside this seed-only scope.
- Integration and browser validation used keyword search. Semantic indexing is reused through `PageService.Publish`, but an embedding-enabled initial import was not exercised. Its configured embedding service must be available on first import.
- Relative links and image destinations remain unchanged and may not resolve in the application, as agreed.

Actual lessons and suggested follow-ups are recorded in [retro.md](retro.md).
