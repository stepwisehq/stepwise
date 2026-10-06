## Plan: MCP published page retrieval

Add `get_page(pageId)` as a small, read-only MCP adapter. Reuse authorized application operations and the Markdown serializer to return the current published content, stable identifiers, revision information, and a StepWise link.

**Steps**

1. **Share authorized retrieval.** Move the read sequence from `PagesController.Get` into `PageService` so HTTP and MCP share organization-scoped lookup and resource `PageOperations.Read` authorization before loading content. Preserve existing HTTP behavior. Retrieve the current publication's exact document ID/version through `DocService.GetDoc` and reconstruct with the existing schema. The legacy `GetPublishedDoc` snapshot flags do not identify the page's current publication. Unpublished pages return a clear error; never fall back to drafts.
2. **Prepare readable content.** *Parallel with step 1.* Reuse `MarkdownDocumentSerializer` with a small MCP-local projection for workflow nodes. Replace them with clearly labeled placeholders containing available names/identifiers and noting that execution details are omitted. Preserve child prose, order, and the original document. Keep the shared serializer's contract and existing image behavior.
3. **Expose the tool.** *Depends on steps 1–2.* Follow `PageSearchTool` conventions for read-only structured output and expected errors. Return `id`, `name`, `url`, `isRunbook`, `content`, and publication metadata using the existing `PagePublicationDto` shape: publication ID/timestamp, document ID/version, and optional workflow ID/revision. Reuse the page URL operation and register explicitly in `Program.cs`. Missing or inaccessible pages must not disclose content or metadata.
4. **Verify and document.** *Depends on step 3.* Apply the verification below, update the MCP README with the contract and search-to-read workflow, and record implementation status and actual validation here. Add a short retrospective on completion.

**Relevant files**

- [PageService.cs](/home/greg/projects/stepwise.worktrees/mcp-feature-expansion-plan/server/src/Pages/PageService.cs) and [Controller.cs](/home/greg/projects/stepwise.worktrees/mcp-feature-expansion-plan/server/src/Pages/Controller.cs) — share authorized retrieval from `PagesController.Get`; reuse `PageService.GetUrl`.
- [DocService.cs](/home/greg/projects/stepwise.worktrees/mcp-feature-expansion-plan/server/src/Documents/DocService.cs) — reuse `GetDoc` for the pinned revision.
- [MarkdownDocumentSerializer.cs](/home/greg/projects/stepwise.worktrees/mcp-feature-expansion-plan/server/src/Documents/MarkdownDocumentSerializer.cs) — reuse `Serialize` after local workflow projection.
- [PageSearchTool.cs](/home/greg/projects/stepwise.worktrees/mcp-feature-expansion-plan/server/src/Pages/Mcp/PageSearchTool.cs) and [PageDto.cs](/home/greg/projects/stepwise.worktrees/mcp-feature-expansion-plan/server/src/Pages/PageDto.cs) — references for the new neighboring tool and publication response shape.
- [Program.cs](/home/greg/projects/stepwise.worktrees/mcp-feature-expansion-plan/server/src/Program.cs) — register the new tool explicitly.
- [McpPageSearch.test.cs](/home/greg/projects/stepwise.worktrees/mcp-feature-expansion-plan/test/src/Integration/McpPageSearch.test.cs) — reuse integration patterns and change discovery to locate tools by name, without an exact tool-count assertion.
- [MCP README](/home/greg/projects/stepwise.worktrees/mcp-feature-expansion-plan/server/src/Mcp/README.md) — document the new tool.

**Verification**

1. **Publication pinning:** publish, edit the draft, retrieve through MCP, then republish and retrieve again. Verify content and revision metadata together.
2. **Workflow projection:** use one representative runbook to verify placeholders, nested prose, ordering, and source immutability. Avoid exact Markdown snapshots.
3. **Unpublished pages:** verify retrieval fails clearly without returning draft content.
4. Reuse existing authorization tests; do not duplicate organization-isolation or resource-authorization tests at the MCP layer. Confirm existing coverage still exercises the checks moved into the service. Add service-level coverage only for a meaningful gap.
5. Run focused new tests and relevant existing regressions, plus a Release server build, using `-m:1` for dotnet commands. Manually exercise search → retrieve returned ID → inspect content/revision → open the StepWise link.

**Decisions**

- Elegant simplicity and readable code are acceptance criteria. Keep the tool thin, related logic together, and the flow easy to follow. Reuse existing services and framework behavior; leave routine method signatures, helper placement, and test organization to the implementing agent.
- Use the configured MCP user and organization. The title is current page metadata; publication metadata identifies the content revision.
- Include readable workflow-step placeholders, as selected in discussion. Current publication only; no drafts, historical-version selection, workflow execution/details, authentication redesign, database migration, asset fetching, pagination, silent truncation, or general serializer changes.
- Tests should protect new behavior. Avoid exhaustive response-property assertions and duplicate tests of SDK validation, transport, serialization, or link generation.
- Started and completed 2026-10-06. Status: implemented and validated.

## Implementation results

- Shared the organization-scoped lookup, organization access check, and resource `PageOperations.Read` check in `PageService.Get`. HTTP retains its existing success, 404, and forbidden behavior; MCP uses the same operation before loading document content.
- Added the explicitly registered, read-only `get_page(pageId)` tool in [PageReadTool.cs](../../../server/src/Pages/Mcp/PageReadTool.cs). It reconstructs the current publication's exact document ID/version through `DocService.GetDoc`, uses the shared Markdown serializer, and returns current page metadata, the shared StepWise URL, and `PagePublicationDto` publication metadata. Unpublished pages produce a clear error without a draft fallback.
- Kept workflow projection beside the tool. Both workflow node types become explicit placeholder paragraphs with available names/identifiers, followed by recursively preserved child prose. Other nodes retain their attributes and marks; the source document and shared serializer are unchanged.
- Updated the [MCP guide](../../../server/src/Mcp/README.md) with the retrieval contract and search-to-read workflow. Discovery tests now select tools by name.

## Validation results

All commands used `-m:1` for .NET builds and tests.

- **26 integration tests passed:** `dotnet test test/StepWise.Server.Test.csproj -m:1 --no-restore --filter 'FullyQualifiedName~McpPageSearchTests|FullyQualifiedName~PageAuthorizationTests|FullyQualifiedName~PageLinksTests'`. New coverage verifies published content and revision metadata remain pinned after a draft edit and advance together after republishing, plus clear unpublished-page errors. Existing HTTP organization isolation and authorization regressions still pass. One service test covers the gap where organization access succeeds but resource Read is explicitly denied.
- **84 tool/serializer/transport tests passed:** `dotnet test server/StepWise.Server.csproj -m:1 --filter 'FullyQualifiedName~PageReadToolTests|FullyQualifiedName~PageSearchToolTests|FullyQualifiedName~McpFeatureTests|FullyQualifiedName~MarkdownDocumentSerializerTests'`. One representative runbook checks named and unnamed placeholders, both workflow node types, nested prose, order, omitted execution configuration, and source immutability without a Markdown snapshot.
- **Release server build passed:** `dotnet build server/StepWise.Server.csproj -c Release -m:1 -v:q`. Existing compiler warnings remain; no build errors.
- **Live search → read → browser check passed:** started an isolated Aspire stack with semantic search disabled and MCP configured for the development user. Searched `MCP`, retrieved the returned ID for the published “MCP pages” documentation page, and inspected Markdown containing `get_page` plus its publication ID, timestamp, and document version 0. A local Playwright browser signed in as Developer, opened the returned StepWise URL, and rendered the “MCP pages” heading. The isolated AppHost was stopped afterward.
- `git diff --check` passed. Implementation review confirmed authorization precedes document loading, retrieval uses the publication reference rather than legacy snapshot flags, and the serializer/image contract remains unchanged.

No commits or pull requests were created. See [retro.md](./retro.md) for lessons.

## Review feedback

Addressed both test refinements: the service test now names resource-read denial and omits the unrelated document change-tracker assertion; publication DTOs are compared directly with strict `Assert.Equivalent` for useful failure diagnostics. The two affected integration tests passed with `dotnet test test/StepWise.Server.Test.csproj -m:1 --filter 'FullyQualifiedName~GetPage_ResourceReadDenied|FullyQualifiedName~GetPage_DraftEditedThenRepublished'`. `git diff --check` also passed. Production behavior was unchanged.
