# Usage documentation and shared Markdown import

Started: 2026-12-16

Status: Complete. Implementation, verification and independent reviews finished.

## Outcome

A reader can open **StepWise Handbook**, follow a short tutorial, and publish and find their first document. Contributors still get **StepWise Documentation**. Both collections become ordinary editable, published, searchable pages through the same importer. There is no flat mode.

| Collection | Selected source files | Non-default workspace (key) |
| --- | --- | --- |
| Development | Existing root, one-level project and recursive server feature READMEs, excluding the new handbook | StepWise Documentation (`documentation`) |
| Usage | Markdown files recursively under the repository's `docs/`, with paths relative to that directory | StepWise Handbook (`handbook`) |

Keep the development selection as it is today, not every file in [specs](../../). Keep the two source roots separate in [server packaging](../../../StepWise.Server/StepWise.Server.csproj): the current one-level wildcard would otherwise include `docs/README.md`, and scanning the existing bundle for every Markdown file could mix collections. Preserve relative paths in build and publish output. Both workspaces participate in existing organization-wide search; separation is for browsing, not access control or search filtering.

## One hierarchy rule

Only selected files create pages. A directory without an imported `README.md` adds no level. For an article, look in its own directory first, then walk upward for the nearest imported README. For a README, start one directory above it. **Never use the collection root README as a parent**: it is the first top-level page. With no eligible parent, the page is top-level.

- Today, [Assistant](../../../StepWise.Server/src/Assistant/README.md) and [Workflow engine](../../../StepWise.Server/src/Orchestration/README.md) remain top-level. Neither intermediate directory has an imported README. Adding a selected server README would group them under it on a fresh import, without creating a page named `src`.
- In the handbook, `getting-started/README.md` is the **Getting started** page. Both `getting-started/create-a-document.md` and a hypothetical `getting-started/tasks/example.md` belong directly beneath it if `tasks/` has no README.

Use the first top-level H1 as the title and keep it in the body. Fall back to a readable file stem or containing directory for a section README; author a titled root README in each collection. After the root introduction, rank siblings by ordinal collection-relative path using slash separators. Enforce the [page tree's three-level limit](../../../StepWise.UI/src/components/widgets/PageList/PageList.tsx) on the resulting hierarchy, not filesystem depth. Report excessive depth with the source path rather than silently flattening it.

## First handbook

Write four real pages, using relative Markdown links that also work in Git:

1. [docs/README.md](../../../docs/README.md) — **Start here**. Explain where the reader is and point to the tutorial.
2. [docs/getting-started/README.md](../../../docs/getting-started/README.md) — **Getting started**. Introduce one concrete example and link to both tasks.
3. [docs/getting-started/create-a-document.md](../../../docs/getting-started/create-a-document.md) — **Create your first document**. Switch to Default, use **Knowledge → + → New document**, rename the document and add useful content.
4. [docs/getting-started/publish-and-find.md](../../../docs/getting-started/publish-and-find.md) — **Publish and find your document**. Publish that example, use **Search pages** to reopen it and verify the result.

Make the instructions usable while switching workspaces. Verify labels and behavior in the running UI. Runbooks are a later writing topic, not a second tutorial in this MVP.

## Implementation phases

1. **Package the two collections and author the handbook.** Keep the existing development resource paths used by the [parser](../../../StepWise.Server/src/Documents/MarkdownDocumentParser.test.cs) and [serializer](../../../StepWise.Server/src/Documents/MarkdownDocumentSerializer.test.cs) tests. Check the actual selected files, including after a rename.
2. **Share import behavior.** Give the [importer](../../../StepWise.Server/src/Pages/MarkdownImport.cs) a collection of relative paths and Markdown, not an audience flag. Determine parents, sibling order and page IDs before resolving links. Resolve relative Markdown file links against the referring file within the selected collection, including forward and reciprocal links. Use the [Markdown parser](../../../StepWise.Server/src/Documents/MarkdownDocumentParser.cs) to distinguish links from code. Preserve external URLs and fragments; heading scrolling is not promised. Leave unselected destinations unchanged: development READMEs legitimately link to unbundled repository files. Catch broken local handbook links in the handbook validation test using the same resolution logic, not a second runtime import mode.
3. **Provision missing workspaces.** Keep organization selection, workspace keys and attribution in the [provisioner](../../../StepWise.Server/src/Pages/DocumentationInitialization.cs). Check each key before reading its bundle. Import parents first, using the workspace page container for roots and the parent's item container for children, as in [ordinary page creation](../../../StepWise.Server/src/Pages/Controller.cs). Reuse document creation and [publication and indexing](../../../StepWise.Server/src/Pages/PageService.cs). Use an [origin-relative page path](../../../StepWise.Server/src/Pages/PagesFeature.cs) with the configured UI prefix, organization ID, workspace ID and page ID. The new workspace is saved inside the transaction before planning to obtain its ID; no request or stored development host is required.
4. **Verify and review the integrated result.** Run the checks below, record outcomes and independent reviews here, and capture lessons in the [retrospective](retro.md).

### Lifecycle and recovery

- Preserve startup and [first-organization creation](../../../StepWise.Server/src/Organizations/OrganizationService.cs) in all environments. Only the lowest-ID organization is eligible. Default remains the landing workspace. Keep the existing StepWise attribution identity without membership or sign-in.
- Each workspace key independently means “already imported”, even if empty. An existing development workspace must not prevent the handbook from appearing on upgrade. Preserve edits, deleted pages, custom names and publication history. Retain the existing exact legacy rename only for the development workspace. Never adopt or overwrite a workspace by display name.
- [Workspace names and keys](../../../StepWise.Server/src/Workspaces/Workspace.cs) are separately unique within the organization, ignoring case. If a different key already owns the desired name, use the first available numbered name for the new workspace (e.g. **StepWise Handbook (2)**). Keep its key stable. Skip the legacy display-name correction if its target name is taken.
- Join the caller's transaction, including [first-run setup](../../../StepWise.Server/src/Data/DatabaseInitializer.cs), or own one transaction for the missing collections. Missing or empty required bundles, invalid hierarchy, parsing, publication or indexing failures must not leave partial imports or completion markers. Surface the cause; fix and restart. First-run failure can block admin setup, so validate the shipped content before release.

## Validation and review

- Extend [existing integration coverage](../../../StepWise.Server.Tests/src/Integration/Documentation.test.cs) for both collections, independent upgrade/skip behavior (including an occupied handbook name), hierarchy, sibling ranks, publication and search. Preserve existing attribution and first-organization checks. Verify rollback on failure and restart after edits or deletions.
- Use a small fixture for gaps in the directory tree, depth, forward/back links and literal code examples. Check the actual handbook for unresolved local links. Avoid pinning editorial wording or duplicating the startup test matrix.
- Inspect build and Release publish output for overlap, missing and stale files. After hosted tests finish, use a fresh isolated installation to click through both collections, follow the tutorial, and search from Default. Check link resolution with a UI path prefix and from supported trailing-slash URLs; adding subpath hosting is out of scope. Check that editing a link does not unexpectedly navigate.
- Planning validation: inspected the existing package rules, selected READMEs, provisioning, publication, routing, UI and tests at `6bf74e7`.

### Planning review

Independent correctness, quality/simplicity and architecture reviews covered the two-collection plan against `6bf74e7`. Retain one resolver with handbook-only validation rather than runtime audience modes. Architecture review identified the upgrade name collision and suggested sibling-relative links. The plan now specifies collision handling and a browser check before choosing the URL form. Concurrent upgrade coordination remains outside the MVP: if two servers see a missing key, uniqueness prevents duplicates but the losing startup may require a restart. These are planning findings, not implementation results.

### Implementation results

- Solution tests with `Category!=RealInference`: 468 passed, three skipped, zero failed. Real-inference tests were not run.

- The [shared importer tests](../../../StepWise.Server/src/Pages/MarkdownImport.test.cs) exercise transparent directories, README ancestry, depth, ordering, path handling, cross-links, code samples and the packaged handbook. All 123 focused Markdown tests passed.
- All 11 focused hosted documentation and [page link](../../../StepWise.Server.Tests/src/Integration/PageLinks.test.cs) cases passed. These include both upgrade directions, preserved edits/deletions, naming conflicts, an injected handbook indexing failure with rollback and retry, and UI path prefixes compared with the named route.
- Compared Debug output, Release output and the Release publish directory with the checkout: 13 development READMEs and four handbook pages matched byte for byte in each. Incremental publish removed the old name after a temporary page was renamed and removed its replacement after deletion.
- Playwright with an isolated Aspire database: followed the four handbook pages and a developer link in read mode, repeated navigation from a trailing-slash URL, and checked that editing a link did not navigate. Created, renamed, wrote and published a handover in Default, found the tutorial from Default, and searched back to the new document from the handbook. Prefix handling was tested in hosted tests, not a subpath-hosted SPA.
- Three fresh independent reviewers checked correctness, quality/simplicity and architecture against the integrated changes from `6bf74e7`. No blocking findings. Retained separate file reading and transactional publication rather than adding a provider framework or holding a new transaction during file I/O. Only work records changed after review.

## Extension: source provenance

Both collections now set two optional attributes on the ProseMirror `doc` root. `sourcePath` is the slash-separated path relative to the collection root. `sourceHash` is lowercase hexadecimal SHA-256 of the decoded Markdown encoded as UTF-8, without the encoding preamble and with line endings intact. The [importer](../../../StepWise.Server/src/Pages/MarkdownImport.cs) computes it before parsing or rewriting links. The hash identifies the imported source, not the current edited content. Two collections can have the same relative path.

The [server schema](../../../StepWise.Server/lib/schemas/v0.json) and [editor extension](../../../StepWise.UI/src/editor/extensions/Base.ts) default both attributes to null for ordinary documents and older snapshots. [Collaboration initialization](../../../StepWise.UI/src/hub-client/HubClient.ts) applies snapshot attributes in the initialization transaction before replaying commits. No hidden content nodes, database migration, backfill, synchronization or change to existing workspace guards.

- Final rerun: .NET solution excluding real inference, 470 passed and three skipped; UI, 127 passed and one skipped. Release publish passed.
- Verified Unicode, LF/CRLF differences, link rewriting, schema parity, collaborative initialization without pending edits, and persisted provenance after edit, restart and republication.
- With an isolated copy and fresh database, Playwright checked the attributes against the handbook source files, opened two editors, observed a peer edit, published and reloaded, and verified null attributes on a new ordinary document. The original interactive installation was left running.
- Independent correctness, simplicity and architecture reviews covered the incremental change. After the browser check, the parser was simplified to create the root with its attributes directly. The collaboration test now replays a text-only edit for the imported case so a dropped hash cannot be masked by a later attribute change. Focused architecture re-review cleared both adjustments.

## Outside this MVP

No generated folder pages, separate flat importer, YAML ordering, index aliases, local media import, preview application, remote Git access, synchronization, refresh UI, separate source mapping table or general provider framework. Search policy is unchanged.
