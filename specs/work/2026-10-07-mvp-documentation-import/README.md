# MVP first run documentation import

- Status: Complete; implementation and focused verification passed.
- Start date: 2026-10-07.
- Scope: Import bundled documentation in every environment for the first organization, and provide workspace switching.

## Goal

On the first eligible run, import the bundled READMEs into a published, editable **StepWise Documentation** workspace belonging to the first organization. Keep **Default** as the default workspace. Add a small workspace switcher so users can reach the documentation through the UI.

Prioritize elegant simplicity, minimal scope, and readable, maintainable code. Extend the existing implementation and framework conventions. Avoid a general provisioning framework, new service interfaces, or abstractions without an immediate need.

## Agreed behavior

- Import in all environments and build configurations; remove dependence on development authentication.
- Limit provisioning to the first organization, defined as the organization with the lowest existing ID. Do not create an organization solely for documentation or provision later organizations.
- If startup finds no organization, do nothing. Import when the first organization is subsequently created, without requiring a restart.
- Existing installations receive the import on their next startup if the first organization has no documentation workspace.
- Use workspace key `documentation`, display name **StepWise Documentation**, and `IsDefault = false`.
- Preserve Default as the landing workspace. Normal organization membership governs documentation access and editing; there are no new authorization rules.
- An existing `documentation` workspace in the first organization is the completion marker, even if empty. Do not reimport, overwrite edits, recreate deleted pages, or automatically add newly bundled READMEs.
- If that existing workspace still has the original display name **Documentation**, change only its name to **StepWise Documentation**. Preserve custom names, workspace IDs, content, and existing attribution. Leave workspaces in other organizations untouched.
- Preserve the existing importer’s atomic publication and indexing behavior. Missing or empty packaged documentation, parsing errors, or publication/indexing failures propagate and roll back the import. Semantic indexing requires the configured embedding service.

## Implementation foundation

[DocumentationInitialization.cs](../../../server/src/Pages/DocumentationInitialization.cs), originally `DevelopmentDocumentationInitialization.cs`, retains the existing separate-workspace import, early completion check, packaged README parsing, and transactional publication. Provisioning now selects the lowest-ID organization in every environment and uses a stable Identity user for attribution.

Reuse [DocService.CreateDoc](../../../server/src/Documents/DocService.cs), [PageService.Publish](../../../server/src/Pages/PageService.cs), and their existing initial-content and transaction support. Keep the current file discovery, root-first ordering, heading-based titles, and ordinary publication/search indexing.

[StepWise.Server.csproj](../../../server/StepWise.Server.csproj) already packages the READMEs for build and publish in every configuration. Packaging changes are not expected.

The UI has an organization menu but no unused workspace selector to connect. Reuse [SwSelect](../../../ui/src/components/Select/Select.tsx), the organization-menu pattern in [Header.tsx](../../../ui/src/screens/shell/Header.tsx), and the existing workspace-list API and workspace routes.

## Implementation phases

### 1. Generalize provisioning

Keep the startup extension and scoped provisioner together. Rename the original `DevelopmentDocumentationInitialization.cs` to [DocumentationInitialization.cs](../../../server/src/Pages/DocumentationInitialization.cs) and remove development-specific type names, guards, and logging text. Update its registration in [PagesFeature.cs](../../../server/src/Pages/PagesFeature.cs).

1. Resolve the first organization and check its documentation workspace before reading files or creating an author. Return when no organization exists or the import is already complete, applying only the legacy display-name adjustment described above.
2. Imported documents and publications require a persisted user. Ensure one stable **StepWise** attribution identity through the existing Identity APIs, with no password, email, external login, organization membership, or administrator privileges, and `OrgId = null`. Keep this small helper local to provisioning; do not introduce a system-account subsystem or alter user schemas. Do not adopt an unrelated account by matching its display name.
3. Use that identity for new page authorship, document authorship, and publication. Existing imported content keeps its original author.
4. Reuse the existing import loop and set the new workspace display name. Keep identity creation, workspace creation, documents, publications, and indexes in the import transaction.
5. Follow [UseExistingOrNewTransaction](../../../core/StepWise.Core/Data/DatabaseFacadeExtensions.cs): join a caller’s transaction and commit only a transaction owned by this call. This is needed because registration already wraps organization creation in a transaction.

No migration, import-status table, background queue, source hashes, refresh mechanism, or distributed initialization coordinator is required for this MVP. Workspace existence remains the completion marker, with its existing limitations.

### 2. Connect the two lifecycle entry points

Depends on phase 1.

1. Replace the development-only call in [ApplicationInitialization.InitializeApplicationAsync](../../../server/src/Startup/ApplicationInitialization.cs) with the generalized initializer, keeping it after database and development-user initialization. This covers existing organizations in every environment.
2. Call the same provisioner from [OrganizationService.CreateOrg](../../../server/src/Organizations/OrganizationService.cs) after saving the organization and Default workspace. Provision only when the newly created organization is the first. This covers both registration and admin creation when startup had no organization.
3. Make organization creation and provisioning participate in one transaction, reusing the caller’s transaction or owning one when necessary. Preserve the outer transaction in [AuthService.RegisterUser](../../../server/src/Auth/AuthService.cs); do not commit it from the importer. A failed import must not leave a partially created organization on this path.

Keep destination selection and import logic centralized. Do not copy provisioning into individual registration, admin, or development-user flows. Do not tie it to [DatabaseInitializer.FirstRun](../../../server/src/Data/DatabaseInitializer.cs): its global flag already exists on established installations, and its invocation depends on automatic migrations being enabled.

### 3. Add workspace switching

Can be implemented independently of phases 1–2, then verified with the importer.

1. Add a small selector beside the organization name in [Header.tsx](../../../ui/src/screens/shell/Header.tsx). Load the active organization’s workspaces through the existing API and show the current workspace name with an accessible label. Reuse `SwSelect`; keep component state local rather than adding a new workspace-store architecture.
2. Selecting another workspace navigates to its existing page-list route. Let the route handling in [Wrapper.tsx](../../../ui/src/screens/Wrapper.tsx) establish the active workspace. Refresh options when the organization changes and ignore stale list responses. Preserve the existing default landing behavior in [AppStore.resolveWorkspace](../../../ui/src/stores/AppStore.ts).
3. Keep state cleanup in [WorkspaceCtx](../../../ui/src/stores/WorkspaceCtx.ts). When the workspace changes, clear the previous page, document, and execution. Fix `setActivePage(null)` so it actually clears the selected page. Ignore page/execution loads that finish after navigation has moved to another workspace; keep this limited to the existing loaders.
4. Check that direct page navigation, browser history, and the existing [assistant workspace navigation](../../../ui/src/features/assistant/assistantTools.ts) still work. Reuse the same state ownership; do not introduce separate navigation behavior for the switcher.

Preserve current save/edit behavior. Do not add workspace creation, renaming, deletion, persistence of a preferred workspace, or a new unsaved-changes workflow.

### 4. Focused verification and completion

Depends on phases 1–3.

Adapt and rename the original `DevelopmentDocumentation.test.cs` to [Documentation.test.cs](../../../test/src/Integration/Documentation.test.cs), using `DocumentationTests` as the class name. Reuse the PostgreSQL harness in [WebApplicationFactory.cs](../../../test/src/Integration/WebApplicationFactory.cs). Give these lifecycle scenarios isolated database state so unrelated tests cannot determine the first organization; avoid adding a new test infrastructure layer.

Cover these behavior groups with a small number of integration tests:

1. **Fresh installation:** non-Development startup without organizations succeeds; creating the first organization imports published, indexed documents immediately; creating a second organization does not import. Default remains default, and the attribution identity has no memberships or administrator access.
2. **Existing installation:** a preexisting first organization without documentation receives it on startup, including with automatic migrations disabled against an already migrated database. Later organizations remain untouched.
3. **Restart preservation:** editing an imported document and restarting preserves page IDs, publication counts, and edited content. The old display name upgrades without reimporting; custom names remain unchanged.

Keep dynamic README discovery and schema/publication/index checks from the existing tests. Avoid fixed README counts, titles, excerpts, or whole-document snapshots. Do not duplicate parser tests or add broad embedding, authentication, or failure-injection suites.

Extend [WorkspaceCtx.spec.ts](../../../ui/src/stores/WorkspaceCtx.spec.ts) only for the changed navigation behavior: switching clears old content, setting the same workspace preserves current content, and a late load cannot restore the previous workspace’s page. Reuse existing assistant navigation tests as regression coverage.

Run:

- `dotnet test test/StepWise.Server.Test.csproj -m:1 --configuration Debug --filter DocumentationTests`
- `pnpm --dir ui test:run src/stores/WorkspaceCtx.spec.ts src/features/assistant/assistantTools.spec.ts`
- `pnpm --dir ui build`
- A Release publish of [StepWise.Server.csproj](../../../server/StepWise.Server.csproj), using `-m:1`, to verify compilation and bundled documentation in the publish output.
- `git diff --check`

Manually verify a non-Development installation: sign in to the first organization, land in Default, switch to StepWise Documentation, open and search a document, switch back, and use browser back/forward. Confirm that the selected workspace and displayed page agree. Use the repository’s Aspire workflow if starting its AppHost; record environment blockers rather than expanding scope.

Update this work record with implementation status and actual validation results. Add `retro.md` for concrete lessons or suggested follow-ups when implementation is complete.

## Scope boundaries

Included: all-environment first-organization provisioning, production-independent author attribution, existing publication/search behavior, the StepWise Documentation display name, and workspace switching.

Excluded: automatic provisioning for every organization, shared cross-organization docs, new permissions, synchronization or reimport, link/image rewriting, parser changes, new import APIs or settings, schema changes, deployment changes, and unrelated cleanup.

The first organization is selected from existing records rather than tracked in a new installation registry. Organization deletion/reassignment and concurrent first-organization creation are outside this MVP. Removing the documentation workspace permits a later startup to import again; this is not a supported reimport UI.

## Completion criteria

- The first organization receives StepWise Documentation in Development and non-Development environments without dependence on a development persona.
- Default stays the default; later organizations are not automatically seeded.
- Existing imports and edits survive restarts.
- Users can switch between Default and StepWise Documentation without stale page content.
- Focused checks pass, or concrete execution blockers are recorded.
- Implementation remains small, readable, and local to the existing feature and UI ownership boundaries.

## Validation record

### Implementation results

All four phases are complete:

- The generalized scoped provisioner runs after database/development-user initialization and during creation of the first organization. Organization creation and import join an existing transaction or commit their own; registration retains ownership of its outer transaction.
- New imports use the stable **StepWise** Identity user, identified by a fixed ID, with no password, email, logins, roles, organization memberships, or system administrator access. No account is adopted by display name.
- The first organization's `documentation` workspace is the completion marker. Only the exact legacy display name is changed; custom names, page IDs, authors, publications, and edited documents remain intact. Default remains the default workspace.
- A local `SwSelect` in the header loads organization workspaces and ignores superseded list responses. Navigation uses the existing workspace routes. Workspace changes clear page/document/execution state, and the existing loaders ignore responses for a departed workspace.
- Browser verification exposed two necessary integration changes: the existing page tree now filters roots by active organization/workspace, and the route handler loads destination pages/executions on ordinary navigation as well as browser history. This preserves search navigation across workspaces and keeps already-open pages in their current mode.
- Five integration tests reuse `AspirePostgres` directly with a fresh database per test; no new test infrastructure or shared first-organization fixture was added.

### Automated verification

| Check | Result |
| --- | --- |
| `dotnet test test/StepWise.Server.Test.csproj -m:1 --configuration Debug --filter DocumentationTests` | Passed: 5 tests. Production startup without organizations, first/second organization creation, caller-owned transactions, Development startup, startup with migrations disabled, publication/schema/full-text indexes, independent attribution, edit/author/ID/publication preservation, legacy rename, and empty custom-name completion marker. |
| `pnpm --dir ui test:run src/stores/WorkspaceCtx.spec.ts src/features/assistant/assistantTools.spec.ts` | Passed: 19 tests across both files, including workspace cleanup, same-workspace preservation, null-page clearing, stale page/execution loads, and assistant navigation regressions. |
| `pnpm --dir ui build` | Passed after the final navigation/list changes. |
| `dotnet publish server/StepWise.Server.csproj -m:1 --configuration Release --output /tmp/stepwise-documentation-publish` | Passed. Published README paths match the repository packaging glob: all 10 bundled READMEs, including the root README. |
| `git diff --check` | Passed. |

The initially missing UI dependencies were installed with `pnpm install --frozen-lockfile`; the lockfile is unchanged. Existing compiler warnings and frontend bundle-size/sourcemap warnings remain outside scope.

### Non-Development browser verification

Started an isolated AppHost using the repository's Aspire workflow. Temporary launch-profile overrides selected **Production**, enabled migration/registration/automatic organization creation, and used the isolated SMTP service; the original launch-profile bytes were restored immediately after startup. Semantic search was disabled for this focused check.

Used local Chromium through the repository's existing Playwright dependency. Registered the first organization through the ordinary registration API, confirmed email through the existing confirmation API using the isolated SMTP message, and signed in through the password-login UI. Confirmed that authentication exposes no development personas.

Passed these checks:

1. Password login lands in Default; its tree contains no imported documentation.
2. Selecting StepWise Documentation shows its documentation tree and opens a published document with rendered content.
3. Switching to Default clears the selected page, document, and execution.
4. Browser back restores the documentation workspace and document; forward returns to Default with cleared selection.
5. Searching from Default finds imported documentation and opens it with the documentation workspace selected.
6. Reloading the direct document URL restores the matching workspace and content.
7. No browser page errors occurred.

The verification AppHost was stopped through `aspire stop`. No deployment, permanent configuration changes, or additional frameworks were introduced.

### Review and remaining limitations

Reviewed the changed provisioning, transaction ownership, Identity attribution, route handling, workspace state, and page-tree boundaries against the agreed behavior. No blocking issues remain.

Provisioning remains a one-time import keyed by workspace existence. It does not synchronize bundled changes or recreate deleted pages. Concurrent first-organization creation, organization deletion/reassignment, and a reimport UI remain outside this MVP. Semantic indexing retains its existing configured-embedding-service dependency; this focused run verified full-text indexing and did not add a separate embedding-service suite.

Concrete lessons are recorded in [retro.md](./retro.md).
