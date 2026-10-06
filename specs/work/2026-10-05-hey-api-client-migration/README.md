# Plan: Hey API client migration

## Status

- Started: 2026-10-05.
- Status: Complete. Hey API is consolidated, application consumers migrated, and AutoRest removed. Validation limitations are recorded below.
- First milestone: A complete, independently tested Hey API client alongside the existing AutoRest client, with the application still using AutoRest.
- Final milestone: The application uses Hey API, verification passes, and obsolete AutoRest code and dependencies are removed.
- Handoff: [Implementation prompt](./handoff.md).

## Goal and agreed decisions

Replace AutoRest with Hey API while retaining the existing server OpenAPI pipeline and generated DTOs. Build the candidate side by side first, then migrate application consumers after its behavior is verified.

- Keep `StepWiseClient`, the `sw` property, and store injection. The wrapper inherits generated named endpoint methods rather than implementing endpoint wrappers.
- Use flat argument objects, such as `sw.pageGet({ orgId, pageId })`.
- Use the Fetch client with `responseStyle: 'fields'`. Consumers extract successful DTOs from `result.data`; request and response metadata remain available.
- Configure `throwOnError: true` in generated typing defaults and runtime configuration, retaining existing exception-based error handling.
- Preserve progress and cancellation through a small XHR upload adapter beneath the generated Fetch client.
- Centralize API version, selected-organization headers, cookie credentials, and error normalization.
- Preserve generated DTO names and public imports where practical. Accept accurate nullable unions and enum constraints rather than disguising them with broad compatibility types.
- Preserve `Date` behavior through schema-based generated transformations. Leave opaque document and response JSON untouched.
- Pin `@hey-api/openapi-ts` to `0.99.0`, whose package declarations and source were inspected during planning. Its Node requirement is compatible with the repository's engines and CI. Validate actual generated output against this version before moving to consumer migration.
- Exclude only the `/f/{orgId}/{fileId}` action from API Explorer/OpenAPI. Keep its route and authorization operational; do not add a global `/api/*` filter.

## Existing architecture and findings

- [AddStepWiseApi and UseStepWiseOpenApi](../../../server/src/Api/ApiConfiguration.cs) use Microsoft.AspNetCore.OpenApi and Asp.Versioning. The production document is `/swagger/1/swagger.json`; the legacy `/swagger/v1/swagger.json` document is intentionally empty.
- [OpenApiTransformers](../../../server/src/Api/OpenApi/OpenApiTransformers.cs) normalize the schema, define shared parameters, preserve arbitrary JSON shapes, and describe raw binary uploads. Reuse this pipeline without unrelated schema cleanup.
- [AutoRest configuration](../../../ui/autorest.md) targets a hardcoded localhost URL and generates [the checked-in SDK](../../../ui/src/client/gen). There is no existing generation script or CI drift check.
- The [captured document](../../../ui/autorest.json) currently contains 47 paths, 55 operations, and 52 schemas. These are observations before excluding the file-download operation, not permanent count assertions.
- [StepWiseClient](../../../ui/src/client/StepWiseClient.ts) extends the generated class and injects mutable `xSwOrgId` during request dispatch. [main.tsx](../../../ui/src/main.tsx) constructs one client, injects it into [RootStore](../../../ui/src/stores/Root.ts), and updates the selected organization through MobX autorun.
- Route `orgId` and the ambient `x-sw-org-id` header are distinct. Preserve that distinction, including requests whose route organization differs from the selected organization.
- [StoryClient](../../../ui/src/stories/StoryClient.ts) and other stories instantiate independent clients. Runtime configuration must remain instance-owned.
- [GetFile](../../../server/src/Files/Controller.cs) serves `/f/{orgId}/{fileId}` and enforces organization and file read authorization. Its generated `fileGet` method has no repository callers. The [editor](../../../ui/src/widgets/Editor/Editor.tsx) and upload responses use file URLs directly.
- AutoRest declarations omit explicit null unions for some wire-nullable properties, while its mapper metadata permits null. Hey API can reveal existing consumer assumptions through `string | null` and `Date | null`.
- Existing generated enum types are broad strings, with unused `Known*` constants. The schema defines string-valued enums; Hey API's stricter output can require local changes to app-owned enums and domain assignments.
- DTO dates are used through `.getTime()` and `DateTime.fromJSDate` in [ActivityContent](../../../ui/src/screens/shell/activityContent/ActivityContent.tsx), [ExecutionStatusBar](../../../ui/src/screens/shell/ExecutionStatusBar.tsx), and [Summary](../../../ui/src/screens/shell/pageContent/Summary.tsx).
- Opaque values include `DocMaterialDto.baseDoc`, `ICommit.steps`, `ExecutionInputDto.value`, `ResponseDto.value`, and arbitrary ProblemDetails extension properties. Date-looking strings within these values are ordinary JSON.
- Four operations upload raw binary bodies: `DocAttachmentCreate`, `FileCreateInOrg`, `ExecutionAttachmentCreate`, and `ExecutionStepAttachmentCreate`. They require media type, filename, and length on the wire; the browser supplies actual `Content-Length`.
- [AuthStore](../../../ui/src/stores/AuthStore.ts) currently installs an Azure policy that calls remote logout on 401. Replace this with local unauthorized notification to avoid recursive logout requests. [AuthStore](../../../ui/src/stores/AuthStore.ts) and [SecretStore](../../../ui/src/stores/SecretStore.ts) also unwrap Azure errors into `ErrorDto`.

## Implementation phases

### 1. Generate the candidate alongside AutoRest

1. Create the implementation work record status and keep it current throughout the work. Follow repository instructions and use pnpm.
2. Add `[ApiExplorerSettings(IgnoreApi = true)]` specifically to `FilesController.GetFile`. Add a focused assertion that the download path and its operation are absent from the real OpenAPI document. Retain existing download-route authorization/version coverage. Do not hide the whole controller or add a global route-prefix filter.
3. Keep the current wrapper, client barrel, generated SDK, AutoRest configuration, and application composition intact during this phase.
4. Introduce a candidate wrapper named `StepWiseClient` at [the proposed location](../../../ui/src/client/hey/StepWiseClient.ts), with generated artifacts under [the proposed candidate output](../../../ui/src/client/hey/gen). Candidate tests may alias the imported class as `HeyStepWiseClient`; do not change application imports yet.
5. Pin Hey API in [the UI package](../../../ui/package.json) and update [the workspace lockfile](../../../pnpm-lock.yaml). Keep AutoRest's current runtime dependencies until cutover succeeds.
6. Add [generation configuration](../../../ui/openapi-ts.config.ts) and a small generation/capture/check entry point under [UI scripts](../../../ui/scripts). Use these commands:
   - `pnpm --dir ui api:capture`: accept an explicit server origin and capture the real versioned document to [the proposed snapshot](../../../ui/openapi.json).
   - `pnpm --dir ui api:generate`: generate from that checked-in snapshot, without starting or contacting the server.
   - `pnpm --dir ui api:check`: generate into a temporary output directory and compare the full generated file tree, detecting changed, missing, and extra files.
7. Keep capture and generation separate. Initially retain the old AutoRest snapshot; the candidate consumes the new snapshot captured after the one-route exclusion. Avoid unrelated live-contract changes.
8. Apply a narrow generator-only projection to an in-memory copy of the captured document:
   - Centralize version `"1"` in generation configuration and replace `{apiVersion}` in generated paths with that value.
   - Remove the shared `apiVersion` path parameter and ambient `x-sw-org-id` header from generated call arguments.
   - Identify parameters by their resolved wire name and location, preserving actual route `orgId`.
   - Remove `Content-Length` arguments from browser upload signatures; the server schema and browser wire requirements remain intact.
   - Preserve operation IDs, DTO schemas, enum values, arbitrary JSON shapes, body serialization, and all other parameters.
9. Configure one instantiable generated `StepWise` class, instance methods, unnested camel-cased operation names, `paramsStructure: 'flat'`, and `responseStyle: 'fields'`. Configure Fetch typing defaults for thrown errors. Enable generated Date response transformers and disable BigInt conversion to preserve numbers.
10. Follow the pinned generator's actual flat body naming and optional second transport-options argument. Do not add manually maintained endpoint methods to improve individual names. Verify the requested `pageGet({ orgId, pageId })` shape without caller-supplied version or organization headers.

Verification: candidate generation is deterministic, the current application still compiles and uses AutoRest, the captured server document excludes only the intended download operation, and the candidate SDK has the expected methods and parameter shapes.

### 2. Complete and verify the candidate runtime

Depends on phase 1. Runtime/error work and upload/DTO compatibility work can proceed independently after the shared transport contract is established.

1. Make the candidate wrapper extend the generated `StepWise` and supply its own configured low-level client. Keep endpoint methods inherited and keep base URL at the origin; versioned paths come from generation configuration.
2. Configure cookie credentials centrally. Add an instance-owned request interceptor that reads current `xSwOrgId` at dispatch and supplies `x-sw-org-id`. Preserve initial organization `0` and avoid global mutable transport configuration.
3. Introduce one client error type carrying status, message, validation code/errors, original payload, and underlying cause where applicable. Normalize `ErrorDto`, ProblemDetails, text/empty HTTP failures, and network failures centrally. Preserve the structure expected by existing form error rendering. Preserve aborted requests as cancellation.
4. Expose an unauthorized callback at the client boundary for later AuthStore integration. Ensure repeated 401s do not produce repeated logout events or secondary logout HTTP requests.
5. Add one focused XHR adapter for generated binary upload requests:
   - Use the already generated request's URL, method, headers, and raw binary payload.
   - Return a Fetch-compatible `Response` with status, headers, and body. Keep generated response parsing, fields envelopes, Date transformers, and error interceptors as the shared processing path.
   - Preserve credentials, filename headers, media type, byte progress, and AbortSignal cancellation, including a signal already aborted before sending.
   - Let the browser supply Content-Length; do not set it manually or introduce multipart encoding.
   - Keep progress callbacks bound to their individual request, including concurrent uploads. Reuse this adapter across all four generated upload methods rather than creating upload-specific endpoint implementations.
6. Re-export candidate generated DTOs from a candidate-local barrel during coexistence. Preserve schema type names; audit enum/nullability differences without widening types to conceal errors.
7. Inspect and test generated Date transformers through DTO references, nested reviews/publications, arrays, and dictionaries. They must leave null/missing dates as such and stop at arbitrary JSON. Do not implement a recursive date-string detector.
8. Add colocated Vitest tests using injected Fetch/XHR test doubles. Compare representative wire requests and DTO transformations against current behavior. Use existing fixtures and typed shapes where useful; record intentional differences rather than asserting exact equivalence to AutoRest's inaccurate nullable declarations.

Verification: the complete candidate passes its transport, error, upload, and DTO tests independently while the application remains on AutoRest. This is the first implementation milestone; it precedes consumer migration.

### 3. Switch application consumers

Depends on phase 2 passing. Consumer migration should proceed together once candidate method signatures and result types are stable.

1. Switch [the public client barrel](../../../ui/src/client/index.ts) and implementation behind the existing `StepWiseClient` import to the candidate. Preserve `sw`, constructors that inject it into stores, and [RootStore](../../../ui/src/stores/Root.ts) ownership.
2. Update [main.tsx](../../../ui/src/main.tsx), [StoryClient](../../../ui/src/stories/StoryClient.ts), and other client construction sites to the new constructor/configuration boundary. Retain selected-organization autorun behavior.
3. Update every generated API call to flat arguments and extract DTOs from `result.data`. Stores that expose DTOs or domain objects continue returning those values; the generated client itself retains fields envelopes.
4. Update optional query arguments and cancellation to the generated signatures and Fetch's `signal`. Preserve useful falsy values such as `false` and `0`, and do not silently change omitted versus null request semantics.
5. Replace Azure request/progress option types with focused client-owned upload options and generated Fetch options. Update [AttachmentStore](../../../ui/src/stores/AttachmentStore.ts), [WorkflowStore](../../../ui/src/stores/Workflow.ts), [Upload](../../../ui/src/stores/Upload.ts), and [editor upload hooks](../../../ui/src/widgets/Editor/hooks.ts).
6. Correct [ActiveStep](../../../ui/src/components/Workflow/step/ActiveStep.tsx) to use upload progress rather than download progress and forward the supplied cancellation signal. Ensure cancellation leaves StepWiseUpload in the Aborted state rather than subsequently marking it Failed.
7. Replace Azure pipeline policy registration in [AuthStore](../../../ui/src/stores/AuthStore.ts) with the candidate's unauthorized callback. Clear local user state and emit the existing logout event with the return URL once. Explicit user logout continues calling the logout endpoint.
8. Remove Azure error unwrapping from [AuthStore](../../../ui/src/stores/AuthStore.ts) and [SecretStore](../../../ui/src/stores/SecretStore.ts); use the centrally normalized error structure.
9. Move deep generated DTO imports in [PageStore](../../../ui/src/stores/Page.ts), [WorkflowTiming](../../../ui/src/components/widgets/charts/workflow/WorkflowTiming.tsx), and [WorkflowVariance](../../../ui/src/components/widgets/charts/workflow/WorkflowVariance.tsx) through the retained public barrel. Fix affected local nullable and enum assignments without duplicating DTO definitions or introducing broad casts.
10. Update existing store tests, story fixtures, and mock result shapes for fields envelopes and flat argument objects, particularly [WorkspaceCtx tests](../../../ui/src/stores/WorkspaceCtx.spec.ts). Preserve [SchemaForm error tests](../../../ui/src/components/SchemaForm/SchemaForm.spec.ts).

Verification: the application and stories use Hey API through existing injection, all consumers compile, stores retain their outward behavior, and error/upload tests cover the integrated behavior.

### 4. Validate the application

Depends on phase 3. Automated checks and browser verification can proceed independently when the application builds.

Run:

- `pnpm --dir ui api:check`.
- `pnpm --dir ui test:run`.
- `pnpm --dir ui build`.
- `pnpm --dir ui build-storybook --disable-telemetry`.
- `pnpm test:e2e:lint`.
- `pnpm test:e2e:typecheck`.
- `dotnet test test/StepWise.Server.Test.csproj -m:1 --configuration Debug --filter FullyQualifiedName~OpenApiIntegrationTests` against its required infrastructure for the action exclusion.

Use the repository Aspire workflow and discovered worktree endpoints when live infrastructure is needed. Avoid hardcoded localhost ports. Run relevant existing Playwright tests against the running application and cover these browser behaviors:

- Login/logout, authentication cookies, expired/invalid-session handling, and one logout notification for 401 failures.
- Organization switching and independently correct route organization versus selected-organization header.
- Page listing/detail, editing, publication, and runbook execution.
- Execution/publication timestamps used as Dates by existing UI components.
- Document load/save/reload with opaque JSON preserved.
- Editor and execution attachment uploads with correct bytes, media type, filename, browser-managed length, progress, cancellation, and download URLs.

Mocked transport tests do not establish browser cookie, XHR progress, or Content-Length behavior. Record actual browser evidence and any checks that cannot run, with the concrete reason.

### 5. Remove AutoRest and consolidate

Depends on successful phase 4 validation.

1. Consolidate the candidate into the final public [StepWiseClient implementation](../../../ui/src/client/StepWiseClient.ts) and generated [output directory](../../../ui/src/client/gen). Update generation configuration and internal imports as part of that move.
2. Remove the temporary candidate layout, old Azure-generated files, [AutoRest configuration](../../../ui/autorest.md), and old [AutoRest snapshot](../../../ui/autorest.json). Keep the new OpenAPI snapshot and generation scripts.
3. Remove Azure client/auth/pipeline dependencies only once their actual imports disappear. Remove other generation tooling only if it is demonstrably unused; avoid unrelated dependency cleanup.
4. Update [UI documentation](../../../ui/README.md), [repository documentation](../../../README.md), and [frontend CI](../../../.github/workflows/build.yaml) for the capture/generate/check workflow. Add the drift check without requiring a running server in frontend CI. Leave historical work records intact.
5. Generate twice and require identical output. Rerun the drift check and relevant checks affected by consolidation; broaden testing only if new changes or failures justify it.
6. Mark this work record Complete only when implementation and required validation are finished. Record compatibility decisions, evidence, and any remaining limitations here; write lessons and suggested follow-ups in [retro.md](./retro.md).

## Required behavior checks

| Area | Acceptance criteria |
| --- | --- |
| SDK | Inherited named methods; flat arguments; no caller-supplied shared version/header; fields envelopes; failures reject centrally. |
| Transport | Selected-organization header read at dispatch, route organization independent, cookies configured, client instances isolated. |
| Responses | Objects, arrays, primitive/string responses, and empty successes have usable generated result types and envelope behavior. |
| DTOs | Required/optional fields, nullable values, schema names/imports, enum wire values, and representative fixtures compile without blanket casts. |
| Dates | Declared dates transform throughout nested DTOs; null/missing values survive; ordinary and opaque date-looking strings stay strings. |
| Uploads | All four operations use raw bytes, correct headers and browser-managed length, per-request progress, cancellation, and shared response/error processing. |
| Errors | ErrorDto validation fields, ProblemDetails, text/empty errors, network errors, cancellation, and one nonrecursive unauthorized event are covered. |
| OpenAPI | Only the file-download action is excluded; route operation remains functional; versioned API generation and existing transformations are retained. |
| Generation | Exact pinned generator, checked-in input/output, deterministic regeneration, full-tree drift verification, and CI integration. |

## Scope boundaries

Included: candidate generation, the one-action OpenAPI exclusion, runtime configuration, uploads, DTO compatibility, consumer migration, removal of obsolete AutoRest artifacts, documentation, CI drift checks, and verification.

Excluded: changes to server routes or authorization, global API-path filtering, unrelated server schema cleanup, changes to opaque document formats, SignalR/collaboration refactors, generic endpoint wrapper generation frameworks, unrelated UI fixes, broad dependency upgrades, deployment, committing, pushing, and pull requests unless separately requested.

## Implementation tracking

- Phase 1: Complete.
- Phase 2: Complete.
- Phase 3: Complete.
- Phase 4: Complete; validation evidence and limitations below.
- Phase 5: Complete.
- Validation: Required generation, client, application, Storybook, OpenAPI, and Chromium checks completed; results below.
- Review: User-approved decisions implemented. Final self-review checked inherited methods, instance-owned configuration, shared upload/error processing, DTO/Date/opaque JSON behavior, consumer result extraction, and removal of obsolete dependencies. User subsequently authorized a local commit. No push, PR, or deployment.

## Generator references

- [Hey API SDK documentation](https://heyapi.dev/openapi-ts/plugins/sdk).
- [Fetch client documentation](https://heyapi.dev/openapi-ts/clients/fetch).
- [Transformer documentation](https://heyapi.dev/openapi-ts/plugins/transformers).
- [Pinned generator package](https://www.npmjs.com/package/@hey-api/openapi-ts/v/0.99.0).

Use the pinned package's actual declarations and generated output when documentation and behavior differ.

## Implementation evidence

- Side-by-side milestone passed before any consumer changes: 12 candidate runtime tests, full UI build, TypeScript build, and 17-file drift check.
- Captured the real versioned document from the isolated worktree server. Compared with the AutoRest snapshot: only `FileGet` removed, no operations added, and schemas identical (46 paths / 54 operations).
- Debug OpenAPI and file-download authorization tests: 14 passed against Aspire PostgreSQL, including the focused download exclusion assertion.
- Built the required legacy ProseMirror bundle before rebuilding the server. Aspire endpoint discovery and capture used this worktree, with IPv4 DNS ordering and the trusted ASP.NET development certificate for Node.
- Generator compatibility: `nesting: 'id'` uses synthesized route IDs in 0.99.0. Use `nesting: 'operationId'` with a never-matching delimiter to retain unnested named operations. Flat JSON body keys use the DTO name; uploads use `body` and wire header names.
- Generator projection puts concrete `application/json` first among existing request media types. The pinned generator selects the first type, and canonical capture ordering otherwise puts `application/*+json` first. No content types or schemas are removed.
- Candidate tests compare route/header/Date behavior with AutoRest; cover cookies configuration, isolated clients, falsy values, errors/401/cancellation, nested Dates/opaque JSON, and all four uploads including concurrent progress. Actual browser evidence is recorded below.

### Cutover validation

- UI suite: 74 passed, 1 existing skipped test. Production UI and Storybook builds passed; expected bundle-size / Tailwind sourcemap warnings remain.
- Initial Chromium run: 6 passed, 1 existing skip, 2 document-content failures. Freshly typed text was erased during SignalR initialization. The baseline comparison and test synchronization resolution are recorded below; the final run passed.
- Browser client checks: 2 passed against the isolated app. Actual Fetch cookies; independent ambient/route organizations; opaque material equality with wire JSON; actual Date instances; all four XHR operations; binary bytes `[0,1,2,127,128,255]`; media type, browser-provided length (server-required and persisted size 6), filenames, upload progress, download routes, and pre-aborted cancellation verified. Execution attachments retain the server's execution/step filename prefix.
- Expired cookie browser check: two protected requests rejected, one local logout event, no recursive logout HTTP request.
- Added integrated AuthStore and StepWiseUpload tests: unauthorized reset after login and cancellation stays Aborted.
- Generated Date compatibility hook uses the pinned generator's transformer DSL for schema-declared dates only. Required fields also preserve null/missing values, avoiding the default epoch/Invalid Date conversions. Opaque JSON is untouched.
- Validation ProblemDetails dictionaries normalize to the existing form error array; original payload/cause remain available.

### Application verification before AutoRest removal

- Existing document journeys now pass after the shared Playwright helper matches the created document's actual SignalR Init before typing. The first attempt incorrectly matched an older connecting editor; fixed by matching `docId`. No application collaboration code changed.
- AutoRest comparison: the two initial failing document journeys passed once, then 6/6 across three baseline repetitions. Hey API's faster response handling exposes the documented early-typing initialization race; this remains a product limitation, not a server/API change.
- Synchronized existing document/runbook suite: 5 passed, 1 existing skip. New UI execution journey passed editing, publication, reload and runbook execution. Authentication suite passed all 3 tests.
- New browser client tests passed both pre-aborted and in-flight XHR cancellation (abort during native upload progress), actual cookies, local state clearing once on concurrent 401s, and four raw upload/download round trips.
- Current UI suite: 74 passed, 1 existing skip; production and Storybook builds pass. Playwright lint passes with 6 pre-existing warnings; typecheck passes. OpenAPI/download tests and drift check pass.

### Final consolidation and validation

- Consolidated the candidate into [StepWiseClient](../../../ui/src/client/StepWiseClient.ts), the [public barrel](../../../ui/src/client/index.ts), and [generated output](../../../ui/src/client/gen). Endpoint methods remain inherited. The side-by-side AutoRest comparison was replaced with the same observed wire expectations after removing its runtime dependency.
- Removed the temporary candidate tree, Azure-generated SDK, AutoRest configuration/snapshot, unused cookie/JWT providers, and unused `@azure/core-auth`, `@azure/core-client`, `@azure/core-rest-pipeline`, and `nswag` UI dependencies. Active UI sources, package configuration, CI, and current user documentation contain no remaining AutoRest/Azure client references.
- Added offline `api:check` to frontend CI and documented capture/generate/check, flat arguments, fields results, Dates, errors, and binary uploads. API version and final generated directory are shared by the config and CLI through [api-config.mjs](../../../ui/scripts/api-config.mjs).
- Generated twice and compared SHA-256 hashes of every generated file: identical, 17 files. Deliberately changed `core/queryKeySerializer.gen.ts`, removed `index.ts`, and added an extra file; `api:check` failed and reported all three. Restored the tree, then `api:check` passed.
- Final production UI and Storybook builds passed after removing AutoRest; frozen-lockfile install passed. `git diff --check` passed.
- Final Chromium suite: **12 passed, 1 existing skipped**. Authentication, document/runbook creation, listing/detail/search, editing, publication, reload, execution, editor image paste, four client upload/download round trips, native upload progress/cancellation, and expired-session handling passed against the isolated worktree app.
- Repeated validation caught initialization after reopening an editor as well as after creation. The shared [KnowledgePage helper](../../../StepWise.Playwright/pages/KnowledgePage.ts) now waits for the matching document's SignalR initialization on both paths. Browser request inspection does not expose XHR Blob bodies reliably; the editor-paste check instead downloads the uploaded image and compares its bytes, while checking actual browser request headers for type, filename, and length.
- Stopped this worktree's isolated Aspire stack after verification. Other worktrees were left alone.

| Command / check | Final result |
| --- | --- |
| `pnpm install --frozen-lockfile` | Passed |
| `pnpm --dir ui api:generate` twice | Identical 17-file output |
| `pnpm --dir ui api:check` | Passed; changed/missing/extra failure paths also verified |
| `pnpm --dir ui test:run` | 74 passed, 1 existing skipped |
| `pnpm --dir ui build` | Passed, including TypeScript |
| `pnpm --dir ui build-storybook --disable-telemetry` | Passed |
| `pnpm test:e2e:lint` | Passed, 6 existing warnings in the page tests |
| `pnpm test:e2e:typecheck` | Passed |
| `dotnet test test/StepWise.Server.Test.csproj -m:1 --configuration Debug --filter 'FullyQualifiedName~OpenApiIntegrationTests\|FullyQualifiedName~FileDownloadAuthorizationTests'` | 14 passed |
| `pnpm test:e2e -- tests/auth.spec.ts tests/hey-api.spec.ts tests/login-page-creation.spec.ts tests/pages.spec.ts` with Aspire-discovered UI origin, HTTPS test setting, and IPv4 DNS order | 12 passed, 1 existing skipped |

### Concrete limitations and follow-ups

- The existing editor-readiness race remains: typing before SignalR initialization can be overwritten. AutoRest baseline repetitions passed, while faster Hey API requests exposed this timing assumption. The migration adds event-based synchronization to browser helpers; it does not change product collaboration behavior. The existing [HubClient skipped regression](../../../ui/src/hub-client/HubClient.spec.ts) and [document Playwright fixme](../../../StepWise.Playwright/tests/pages.spec.ts) remain. See [retro.md](./retro.md).
- Actual browser organization-header changes and independent route organizations passed. The real organization dropdown switch was not exercised: the development persona has one seeded organization, so the [header](../../../ui/src/screens/shell/Header.tsx) hides the selector. Dispatch-time changes and instance isolation are additionally covered by unit tests; a multi-membership browser fixture remains a follow-up.
- All four execution/document/file upload endpoints were exercised with real Chromium XHR and downloads; the editor paste path was also exercised through the UI. Execution drag/drop was not verified through the UI: [ActiveStep](../../../ui/src/components/Workflow/step/ActiveStep.tsx) supplies no media types and [FileUploader](../../../ui/src/components/FileUploader/FileUploader.tsx) defaults to an empty accepted list, which rejects every drop. Progress/signal wiring and Aborted state are implemented and tested; adjusting that unrelated acceptance configuration remains a product follow-up.
- Live browser checks used Chromium against the Development Aspire app. Firefox, WebKit, and a deployed production environment were not exercised. The production bundle and Storybook were built locally.
- Existing large-bundle, Tailwind sourcemap, and Tiptap peer-dependency warnings remain. No broad dependency upgrades or unrelated UI changes were made.

### Follow-up UI ESLint verification

- Ran `pnpm --dir ui exec eslint .` when asked about UI lint. It failed: the newly added AuthStore/Upload test files used two-space indentation, other source files had existing formatting errors, and the command also traversed generated Storybook assets.
- Fixed indentation in the two new tests with their existing ESLint rules. Re-ran `pnpm --dir ui exec eslint src --format json`: **12 errors, 239 warnings**. All remaining source errors are in files unchanged from HEAD; they are indentation/semicolon errors outside this migration.
- The existing UI ESLint configuration excludes the entire client subtree. UI lint is not currently a passing repository gate; this does not replace the successful TypeScript/client/browser checks above.
- Re-ran the UI tests after formatting: **74 passed, 1 existing skipped**. No unrelated lint cleanup was performed.

### Commit authorization

The user authorized committing the completed changes after validation. AutoRest had already been removed in phase 5; its removal is included in the migration commit. No push, PR, or deployment is authorized.

Staging review exposed blank-line trailing spaces in the pinned generator's native SDK output. The earlier unstaged diff check excluded these new files. The generated tree is retained exactly as generated, so offline drift verification remains authoritative; handwritten changes pass whitespace checks.
