# Microsoft OpenAPI migration

Status: Complete (2026-09-22).

Start date: 2026-09-22

## Objective and agreed decisions

Replace Swashbuckle's OpenAPI generator with Microsoft.AspNetCore.OpenApi, retain Swagger UI, and preserve the existing AutoRest client contract.

- The user explicitly approved including the official Asp.Versioning.OpenApi integration and upgrading API-versioning packages from 7.x to 10.x.
- Preserve OpenAPI 3.0 initially, existing document URLs, version names, route placeholders, operation IDs, shared parameters, and generated-client behavior.
- The user requires **individual sign-off on contract corrections**: "I'd like to sign off on these sorts of changes individually..."
- Approval of the migration does not approve incidental schema, header, requiredness, client-signature, or runtime behavior changes. Prepare concrete before/after evidence and client impact for each proposed correction before requesting a decision. Continue independent migration work while a decision is pending.
- The migration preserves every unapproved contract behavior. Optional corrections remain separate decisions and are not prerequisites for keeping the migrated generator behavior-compatible.

## Scope

Included: generator replacement, Swagger UI retention, official versioning integration, custom filter/schema/annotation migration, serialization alignment, contract verification, reviewed AutoRest regeneration, and dependency cleanup.

Excluded: OpenAPI 3.1 adoption, replacing AutoRest, changing runtime API behavior, adding authentication documentation, build-time document generation, unrelated NSwag cleanup, and unapproved contract corrections.

Follow [repository instructions](../../../AGENTS.md) and [server feature conventions](../../server-feature-conventions.md). Keep shared API infrastructure in named registration methods, feature composition explicit, and middleware/startup behavior visible. Use pnpm and `-m:1` for dotnet restore/build/test commands. Consult the repository Aspire skills before starting or managing the application.

## Research findings

The application targets .NET 10. Existing generation uses Swashbuckle 6.5.0 and Asp.Versioning 7.0.0. There are exactly five registered filter classes, one schema override, a version-document configurator, and 17 summary-only SwaggerOperation annotations. No additional custom schema filters, security definitions, or XML-doc setup were found.

### Customization inventory and proposed ports

| Existing customization | Current behavior | Microsoft migration approach |
| --- | --- | --- |
| [ConfigureSwaggerOptions](../../../server/src/Util/ConfigureSwaggerOptions.cs) | Registers discovered version documents; sets title, version, description, deprecation and sunset descriptions/links. | Official versioned-document integration plus document customization preserving StepWise metadata. Avoid duplicate behavior already provided by the integration. |
| [GlobalParameterDocumentFilter](../../../server/src/Util/OpenApi/GlobalParameterDocumentFilter.cs) | Shared required path parameter apiVersion; document-version default; x-ms-client-default extension. | Document transformer preserving the shared parameter and operation references. |
| [SwaggerDefaultValues](../../../server/src/Util/OpenApi/SwaggerDefaultValues.cs) | Deprecation, response media-type pruning, parameter descriptions/defaults/requiredness, version references. | Verify native Microsoft/versioning handling first; retain only missing behavior and shared version-reference handling. Do not mechanically port historical Swashbuckle workarounds. |
| [BinaryPayloadFilter and FileUploadAttribute](../../../server/src/Util/OpenApi/OpenApiExtensions.cs) | application/octet-stream string/binary bodies; upload headers; removal of synthetic dto parameter; org parameter integer type. | Operation transformer selected by upload metadata; preserve four existing raw-body upload contracts and avoid duplicate parameters. |
| [OrgIdDocumentFilter and OrgIdOperationFilter](../../../server/src/Util/OpenApi/OrgHeaderFilter.cs) | Shared required integer x-sw-org-id header, referenced by every operation. | Document/operation transformations retaining the shared component and global scope. |
| [JsonSchema MapType registration](../../../server/src/Api/ApiConfiguration.cs) | Json.Schema.JsonSchema represented as a plain object. | Targeted schema transformer where necessary. No current public DTO directly exposing this type was found; the task endpoint serializes its schema to a string. |
| Summary annotations in [Runbooks](../../../server/src/Runbooks/Controller.cs) and [Workspaces](../../../server/src/Workspaces/Controller.cs) | 13 and 4 summaries respectively; no annotation operation-ID overrides. | Built-in EndpointSummary metadata, preserving all summaries and route-name-based operation IDs. |

The four upload actions are file creation in [Files controller](../../../server/src/Files/Controller.cs), document attachment in [Documents controller](../../../server/src/Documents/Controller.cs), and execution/step attachment in [Orchestration controller](../../../server/src/Controllers/Orchestration.cs).

### Consumer and hosting constraints

- [AutoRest configuration](../../../ui/autorest.md) consumes `/swagger/1/swagger.json`, pins @autorest/typescript 6.0.14, and writes the [checked-in client](../../../ui/src/client/gen). No generation script or CI generation step was found.
- The [checked-in document](../../../ui/autorest.json) uses OpenAPI 3.0.1, with 47 paths, 55 operations, and 50 schemas. Treat these as snapshot observations, not authoritative live counts.
- Shared `#/components/parameters/apiVersion` includes string default "1" and x-ms-client-default "1". Shared `#/components/parameters/orgId` describes x-sw-org-id. Inlining these can change AutoRest client properties and method signatures.
- The [generated StepWise client](../../../ui/src/client/gen/stepWise.ts) has client-level apiVersion and xSwOrgId properties. [StepWiseClient.sendOperationRequest](../../../ui/src/client/StepWiseClient.ts) injects the current organization, and [UI composition](../../../ui/src/main.tsx) changes it when the selected organization changes.
- [Editor uploads](../../../ui/src/widgets/Editor/hooks.ts) and [attachment uploads](../../../ui/src/stores/AttachmentStore.ts) depend on generated binary-body method shapes.
- [API configuration](../../../server/src/Api/ApiConfiguration.cs) registers manual "v1" alongside the discovered version group "1". Current routes retain `{apiVersion}` placeholders. Do not copy sample group formatting or URL-substitution settings that change those contracts.
- [Program](../../../server/src/Program.cs) exposes docs/UI in all Debug environments, and in Release only when Development. Preserve this gate. Swagger middleware currently runs before organization/auth middleware; MapOpenApi endpoint execution occurs later, so anonymous access requires verification.
- MVC JSON settings currently add JsonStringEnumConverter. Microsoft.AspNetCore.OpenApi 10.0.11's schema service consumes Microsoft.AspNetCore.Http.Json.JsonOptions. Share the intended enum configuration between both options paths without changing existing runtime serialization.
- Inspect JSON shape changes particularly for requiredness/nullability, dictionaries, JsonElement, JsonNode, and the PolyJson-converted [ResponseDto](../../../core/StepWise.Abstractions/Dto/Orchestration.cs). Do not assume third-party converter polymorphism maps automatically to Microsoft schemas.

### Package/API evidence

Package metadata and public APIs were inspected during planning with dotnet-inspect; upstream documentation and versioning source were also read. Proposed versions are pinned starting points, not a claim that a combined application build has passed:

| Package | Proposed version | Evidence/constraint |
| --- | --- | --- |
| Microsoft.AspNetCore.OpenApi | 10.0.11 | Matches current ASP.NET Core packages; requires Microsoft.OpenApi >=2.7.5 and <3.0.0. |
| Asp.Versioning.OpenApi | 10.2.3 | Depends on MVC ApiExplorer >=10.2.1, Microsoft.AspNetCore.OpenApi >=10.0.10, and Microsoft.OpenApi >=2.7.5 and <3.0.0. |
| Asp.Versioning.Mvc / Asp.Versioning.Mvc.ApiExplorer | 10.2.1 | Compatible baseline for the approved integration. |
| Swashbuckle.AspNetCore.SwaggerUI | 10.2.3 | Standalone UI package; no direct NuGet dependencies in inspected net10.0 group. |

Use the API-versioning builder's AddOpenApi configuration and MapOpenApi(...).WithDocumentPerVersion(), rather than implementing dynamic registration with an extra service provider. Explicitly select OpenApi3_0. Microsoft.OpenApi 2.x uses typed references such as OpenApiParameterReference and updated schema/value APIs; old Microsoft.OpenApi.Models/OpenApiAny assumptions do not carry over unchanged.

References:

- [Microsoft document generation](https://learn.microsoft.com/aspnet/core/fundamentals/openapi/aspnetcore-openapi?view=aspnetcore-10.0)
- [Microsoft transformer guidance](https://learn.microsoft.com/aspnet/core/fundamentals/openapi/customize-openapi?view=aspnetcore-10.0)
- [Swagger UI with Microsoft generation](https://learn.microsoft.com/aspnet/core/fundamentals/openapi/using-openapi-documents?view=aspnetcore-10.0)
- [Versioning integration registration at inspected commit](https://github.com/dotnet/aspnet-api-versioning/blob/1a22bb4281c03d44f387169eefa46765a6219118/src/AspNetCore/WebApi/src/Asp.Versioning.OpenApi/DependencyInjection/IApiVersioningBuilderExtensions.cs)
- [Document-per-version endpoint support at inspected commit](https://github.com/dotnet/aspnet-api-versioning/blob/1a22bb4281c03d44f387169eefa46765a6219118/src/AspNetCore/WebApi/src/Asp.Versioning.OpenApi/Builder/IEndpointConventionBuilderExtensions.cs)

## Implementation phases

### Phase 1 — Establish the current contract

Status: Complete (2026-09-22).

1. Capture fresh live Swashbuckle output before dependency changes. Record document names, paths/operations, operation IDs, schemas, summaries, shared parameters, request bodies, responses, and media types.
2. Inspect both `/swagger/1/swagger.json` and `/swagger/v1/swagger.json`. Preserve observed behavior initially; any removal or aliasing needs separate review.
3. Run the existing AutoRest version against the fresh baseline into a temporary output directory. Distinguish pre-existing snapshot/client drift from migration-induced differences. Override input and output paths so the baseline exercise does not overwrite checked-in client files.
4. Add behavior-focused characterization tests using [ServerIntegrationFixture and CustomWebApplicationFactory](../../../test/src/Integration/WebApplicationFactory.cs). Cover anonymous document retrieval, the operation set, and shared parameter contracts. Prefer selected object-level comparisons to a brittle whole-document snapshot assertion.

Exit condition: reproducible current document/client baselines and recorded compatibility expectations.

Baseline result:

- Started the AppHost with `aspire start --isolated`, waited for the `server` resource, and captured both document URLs anonymously from the Aspire-discovered HTTPS endpoint.
- `/swagger/1/swagger.json` returned 200 with OpenAPI 3.0.1, title `StepWise API`, version `1`, 47 paths, 55 operations, 50 schemas, and shared `apiVersion`/`orgId` parameters. Its SHA-256 is `bbfc8bf3d66190360de35639b270f209c955a085a326f8aee0208243b0a4cdd8`, byte-for-byte identical to [the checked-in document](../../../ui/autorest.json).
- `/swagger/v1/swagger.json` returned 200 with title `StepWise API`, version `v1`, no paths, and the same two shared parameter components. Its SHA-256 is `716088d9852b6140b603aec07bfc04c91e5e706a682e2d672b6326d3bfbaaf2b`.
- AutoRest CLI 3.8.0/core 3.10.9 with `@autorest/typescript` 6.0.14 generated five files from the captured `1` document in a temporary output directory. The result has no diff from [the checked-in client](../../../ui/src/client/gen), so there is no pre-existing document or client drift.
- AutoRest repeated existing warnings for untyped `ProblemDetails.additionalProperties`, `DocMaterialDto.baseDoc`, `ICommit.steps`, `ExecutionInputDto.value`, and `ResponseDto.value`, plus the bodyless `SecretListInOrg` media type. These are baseline observations, not migration changes.

### Phase 2 — Replace generation and port customizations

Status: Complete (2026-09-22).

5. Update [server dependencies](../../../server/StepWise.Server.csproj), [core dependencies](../../../core/StepWise.Core.csproj), and [central versions](../../../Directory.Packages.props) following existing conventions. Add the packages above, upgrade versioning, remove the Swashbuckle umbrella/annotations references, and retain SwaggerUI only. The core annotation reference has no usages.
6. Replace generation registration in [ApiConfiguration](../../../server/src/Api/ApiConfiguration.cs) with the official versioning integration. Explicitly select OpenAPI 3.0; preserve group "1", default/unspecified version behavior, and parameterized version routes. Map `/swagger/{documentName}/swagger.json` with document-per-version support. Keep Swagger UI at `/swagger` with discovered versions and preserve the [Program exposure gate](../../../server/src/Program.cs).
7. Port the inventory above to document, operation, and schema transformers. Keep related logic local, use existing metadata, and avoid a general filter-adapter framework. Preserve shared parameter references and ensure they resolve. Respect transformer execution order: schema, operation, then document.
8. Share intended string-enum serializer configuration between MVC and HTTP JSON options. Inspect custom-converted DTOs, arbitrary JSON, requiredness, and nullability. Add narrowly targeted compatibility transformations only where needed; record proposed contract corrections for individual review.
9. Verify anonymous UI/document access with the new endpoint placement and stable title/version/deprecation metadata. Verify default versioning behavior and document grouping after the versioning major upgrade.

Exit condition: Microsoft-generated documents and Swagger UI work; every substantive contract difference has been identified.

Implementation result:

- Replaced Swashbuckle generation with `Microsoft.AspNetCore.OpenApi` and the official `Asp.Versioning.OpenApi` document-per-version integration in [API configuration](../../../server/src/Api/ApiConfiguration.cs). OpenAPI remains explicitly configured for the 3.0 family and route templates remain parameterized.
- Upgraded API versioning to 10.2.x, retained only the standalone Swagger UI package, and removed the Swashbuckle generator and annotations dependencies. Resolved packages are `Asp.Versioning.Mvc`/`Mvc.ApiExplorer` 10.2.1, `Asp.Versioning.OpenApi` 10.2.3, `Microsoft.AspNetCore.OpenApi` 10.0.11, `Microsoft.OpenApi` 2.7.5, and `Swashbuckle.AspNetCore.SwaggerUI` 10.2.3.
- Replaced the five filters and schema override with focused Microsoft transformers in [OpenApiTransformers.cs](../../../server/src/Util/OpenApi/OpenApiTransformers.cs). They retain shared parameter references, upload bodies and headers, descriptions, response shapes, requiredness/nullability, arbitrary JSON/custom converter schemas, and historical path ordering.
- Replaced the 17 Swagger annotations with built-in endpoint summary metadata in the [Runbooks controller](../../../server/src/Runbooks/Controller.cs) and [Workspaces controller](../../../server/src/Workspaces/Controller.cs).
- Shared the string-enum converter between MVC and HTTP JSON settings so Microsoft schema generation sees the same intended serializer behavior as runtime MVC.
- Preserved the observed empty `/swagger/v1/swagger.json` document as a compatibility endpoint and retained `/swagger/1/swagger.json` as the production document consumed by AutoRest.

### Phase 3 — Review differences and validate consumers

Status: Complete (2026-09-22). All identified corrections were reviewed individually; only approved decision #1 changed the contract.

10. Compare fresh old/new documents semantically. Regenerate into temporary output using the same AutoRest TypeScript version. Review public method signatures, parameter placement, client properties, enums, nullable/required DTO members, uploads, and response shapes. Ignore harmless ordering/formatting differences; do not hide substantive differences through normalization.
11. Present each proposed correction individually with before/after document fragments, affected endpoints, generated-client impact, runtime implications, recommendation, and approval status. Preserve unapproved behavior or explicitly leave the dependent migration item unresolved. Continue independent work without treating silence as approval.
12. Update the checked-in document and client only after reviewing differences and obtaining any required individual approvals. Generate through AutoRest; do not hand-edit generated files. Remove obsolete generator code and verify the only remaining Swashbuckle dependency is UI hosting.
13. Complete automated/manual validation below. Update this work record with results and decisions; add a neighboring retro.md for actual lessons and follow-ups. Mark completion only when required work and approvals are resolved.

Exit condition: verified migration, reviewed client output, no unapproved contract changes, and recorded validation.

Review result:

- Before approved corrections, an object-order-insensitive comparison of the complete baseline and migrated production documents found only two serialization/metadata differences: the OpenAPI writer emits `3.0.4` instead of `3.0.1` (still the approved 3.0 family), and Microsoft generation emits the nine controller tags at document level. Paths, operations, operation IDs, summaries, parameters, request bodies, responses, and all 50 schemas compared equal. Decision #1 then intentionally added `required: true` to `x-sw-filename` on the four uploads.
- Counts remain 47 paths, 55 operations, and 50 schemas. Both shared parameters and every operation reference are unchanged. The legacy `v1` document is semantically identical to the captured baseline.
- Before approved corrections, AutoRest CLI 3.8.0/core 3.10.9 with TypeScript 6.0.14 regenerated a behavior-compatible client. The only migration-induced generated-code delta was property declaration/mapper order for four inherited fields: `StepActivityDto.runbookExecutionId`, `StepActivityDto.runbookName`, `ExecutionAttachmentDto.executionId`, and `ExecutionAttachmentDto.stepId`. Decision #1 then intentionally changes the four upload signatures exactly as recorded below.
- The checked-in [OpenAPI document](../../../ui/autorest.json) is byte-identical to the final live Microsoft-generated document, and the checked-in [generated client](../../../ui/src/client/gen) is byte-identical to a fresh AutoRest output from it.

## Individual contract-review queue

All items below are findings, **not approved corrections**. The versioning package upgrade itself is approved; these behavior changes are not.

| Item | Current issue | Proposed individual review | Status |
| --- | --- | --- | --- |
| Defaulted parameters | SwaggerDefaultValues could reference apiVersion for any parameter receiving a default. | Determine whether any current operation was affected. | Closed for migration: no non-version parameter is affected and output matches the baseline. No correction is proposed. |
| Upload filename | Filter marks x-sw-filename optional; [FileCreateDto](../../../server/src/Files/FileDto.cs) marks it required. | Review requiredness and resulting generated upload signatures. | Approved individually, implemented, regenerated, and validated. |
| Content-Type upload header | Explicit header parameter is redundant with the body media type. | Review removal independently of Content-Length and filename. | User chose **Keep explicit**; no contract/client change applied. |
| Content-Length upload header | Browser-controlled header is currently a required generated argument. | Review generated-client implications separately. | User chose **Keep argument**; no contract/client change applied. |
| Organization header | Required globally in docs, including anonymous operations; [organization middleware](../../../server/src/Organizations/OrganizationsFeature.cs) tolerates missing/invalid values. | Review whether auth operations should retain the ambient tenant header. | User chose **Keep globally** because authentication is scoped to one selected organization at a time; no contract/client change applied. |
| Arbitrary JSON/custom converters | The baseline exposes JsonNode CLR internals such as options/parent/root. | Review each affected schema and client type separately before accepting corrections. | Preserved exactly; no correction applied or decision required for migration. |
| Extra v1 document | Manual "v1" registration coexists with discovered "1". | Observe live output before proposing removal or aliasing. | Preserved exactly; no correction applied or decision required for migration. |

New substantive differences found during implementation join this queue; they are not implicitly approved by the migration scope.

### Decision #1 — make `x-sw-filename` required

Status: Approved individually by the user, implemented, regenerated, and validated (2026-09-22).

Affected operations: `DocAttachmentCreate`, `FileCreateInOrg`, `ExecutionAttachmentCreate`, and `ExecutionStepAttachmentCreate`.

Current document fragment:

```json
{
  "name": "x-sw-filename",
  "in": "header",
  "schema": { "type": "string" }
}
```

Proposed fragment:

```json
{
  "name": "x-sw-filename",
  "in": "header",
  "required": true,
  "schema": { "type": "string" }
}
```

Generated-client impact was measured by applying only that document change and regenerating with the pinned AutoRest version. For each of the four methods, `xSwFilename?: string` is removed from the optional-parameters interface and a required positional `xSwFilename: string` argument is inserted immediately before `options`. The mapper changes from `parameterPath: ["options", "xSwFilename"]` to `parameterPath: "xSwFilename"` with `required: true`. No models, responses, routes, or other request parameters change.

The two active UI call sites already always supply a filename, but [AttachmentStore.ts](../../../ui/src/stores/AttachmentStore.ts) and [editor hooks](../../../ui/src/widgets/Editor/hooks.ts) would need to move it from the options object to the new positional argument. [FileCreateDto](../../../server/src/Files/FileDto.cs) declares the header required, but paired live requests showed that complex `[FromHeader]` binding does not enforce that declaration consistently: otherwise identical file-create requests with and without the header both reached authorization and returned 403, while execution-attachment requests with and without it both passed binding/auth and reached the nonexistent-execution 400. A missing filename is therefore not automatically rejected as a validation error.

Downstream behavior is also inconsistent. File and document uploads pass `dto.Name` to the non-null `Blob.Name` field and would likely fail during persistence; execution uploads interpolate it into a prefixed name and could produce a meaningless trailing-slash filename. Existing UI callers avoid both cases by always supplying the header.

Recommendation presented: keep the OpenAPI header optional in this migration, then make runtime validation and the contract required together. After reviewing the live enforcement evidence and generated-client impact, the user explicitly chose **Require in docs now**. The document now marks the header required, AutoRest has regenerated all four signatures, and the two active UI callers pass the filename positionally. Server validation behavior remains unchanged and is recorded as a follow-up rather than silently expanded into this correction.

Validation after the approved correction: 6/6 focused Debug OpenAPI tests, the complete Debug solution suite, 2/2 Release OpenAPI/exposure tests, UI production build, and 5/5 UI tests passed. The checked-in client is byte-identical to fresh AutoRest output.

### Decision #2 — remove the explicit upload `Content-Type` parameter

Status: Resolved individually (2026-09-22). The user chose **Keep explicit**; the checked-in contract continues to preserve the required header and caller-selected media type.

Affected operations: `DocAttachmentCreate`, `FileCreateInOrg`, `ExecutionAttachmentCreate`, and `ExecutionStepAttachmentCreate`.

Current document fragments:

```json
{
  "name": "Content-Type",
  "in": "header",
  "required": true,
  "schema": { "type": "string" }
}
```

```json
"requestBody": {
  "content": {
    "application/octet-stream": {
      "schema": { "type": "string", "format": "binary" }
    }
  }
}
```

The proposed document removes only the explicit header parameter; the binary request body and its `application/octet-stream` media type remain. This is more idiomatic OpenAPI because request `Content-Type` is normally selected by the request body's content map rather than modeled as a separate header parameter.

Generated-client impact was measured by applying only that removal and regenerating with the pinned AutoRest version. AutoRest removes the required positional `contentType: string` argument from all four methods and replaces its required header mapper with a constant `Content-Type: application/octet-stream`. No model, response, route, body, filename, content-length, or organization parameter changes.

Runtime/client impact is substantive: both active UI upload paths currently pass `file.type`, and [FileCreateDto](../../../server/src/Files/FileDto.cs) stores that header as the blob media type used when files are served. The proposed client would instead label every upload `application/octet-stream`, losing values such as `image/png`. That can change browser rendering/download behavior and would undermine editor image uploads even though the wire body remains binary.

Recommendation accepted: keep the explicit required `Content-Type` parameter for now. It is awkward OpenAPI, but it preserves current client and persisted-media-type behavior. A future upload-contract redesign can model supported media types intentionally and verify downstream serving behavior before removing the argument.

### Decision #3 — remove the explicit upload `Content-Length` parameter

Status: Resolved individually (2026-09-22). The user chose **Keep argument**; no contract/client change was applied.

Affected operations: `DocAttachmentCreate`, `FileCreateInOrg`, `ExecutionAttachmentCreate`, and `ExecutionStepAttachmentCreate`.

Current document fragment:

```json
{
  "name": "Content-Length",
  "in": "header",
  "required": true,
  "schema": { "type": "integer" }
}
```

The proposed document removes only this parameter. The raw binary request body, caller-selected `Content-Type`, required filename, organization/version parameters, routes, and responses remain unchanged.

Generated-client impact was measured by applying only that removal and regenerating with the pinned AutoRest version. AutoRest removes the required positional `contentLength: number` argument from all four methods and deletes the corresponding header mapper. No replacement client option or model is introduced; all other signatures and request mappers remain the same. The two active UI call sites would stop passing `file.size`.

For the current browser UI, `Content-Length` is a forbidden script-controlled header: Fetch computes it from the `File` body. The installed Azure Node transport likewise adds `Content-Length` automatically when it can determine the body length. The generated positional value is therefore redundant for those known-size bodies even though the actual header remains present on the wire.

The server nevertheless relies on a known length. [FileSystem.SaveAsync](../../../server/src/Files/FileSystem.cs) persists `FileCreateDto.ContentLength` as `Blob.Size`; it reads the request body to completion but does not count bytes or validate that value. A chunked or otherwise unknown-length body can be physically read, but it is not correctly supported because a missing value binds as the default `0` and leaves incorrect metadata. Keeping the generated argument also preserves non-browser stream callers that know the total length even when their transport cannot infer it.

Revised recommendation accepted: keep the explicit required `Content-Length` parameter for the endpoint as currently implemented. The cleaner future correction is to make the server count or validate bytes itself and only then remove the public client argument.

### Decision #4 — omit the organization header from auth operations

Status: Resolved individually (2026-09-22). The user chose **Keep globally**; all operations retain the shared organization-header reference.

Affected operations: the 10 operations on `AuthController`—`AuthGet`, `AuthDevelopmentLogin`, `AuthLogin`, `AuthLogout`, `AuthLoginExternal`, `AuthRemoteCallback`, `AuthRegister`, `AuthEmailConfirm`, `AuthPasswordForgot`, and `AuthPasswordReset`. No organization, user, file, orchestration, runbook, secret, or workspace operation is included in this decision.

Current operation fragment:

```json
"parameters": [
  { "$ref": "#/components/parameters/apiVersion" },
  { "$ref": "#/components/parameters/orgId" }
]
```

Proposed operation fragment:

```json
"parameters": [
  { "$ref": "#/components/parameters/apiVersion" }
]
```

The shared `orgId` component remains unchanged because non-auth operations still use it. Only its reference is removed from these 10 operations.

Generated-client impact was measured by applying only those removals and regenerating with the pinned AutoRest version. The client constructor and `xSwOrgId` property remain required because other operations still reference the shared parameter. No public method signature, model, response, route, body, or call site changes. The only semantic mapper change is that the 10 auth operation specs stop sending `x-sw-org-id`; AutoRest also mechanically reorders the shared mapper declaration and several unaffected header arrays without changing their values.

Endpoint-local evidence: [AuthController](../../../server/src/Auth/Controller.cs) is class-level anonymous and does not currently consume `IOrgAccessor`; live `AuthGet` and development-login requests succeeded without the header, and [organization middleware](../../../server/src/Organizations/OrganizationsFeature.cs) maps a missing header to `-1` and continues. On those facts alone, removing the references would not change today's handler results.

System-design and history evidence outweigh that local view. The January 2024 multi-tenant change introduced request-scoped `OrgAccessor`, the organization-header middleware, the global OpenAPI filter, the [StepWiseClient wrapper](../../../ui/src/client/StepWiseClient.ts), and UI selected-organization synchronization together. The client starts with tenant `0`, then updates `xSwOrgId` whenever the selected organization changes. The header is therefore an ambient tenant-context invariant for every generated request, distinct from authentication and from route `orgId` values. Keeping it uniform also allows future tenant-aware auth policy/audit behavior without another transport-contract change.

Revised recommendation accepted: keep the required shared organization header on auth operations and all other generated operations. The user confirmed the design rule that a user is authenticated to only one organization at a time, so every generated request carries that selected ambient tenant context.

## Relevant files and testing architecture

The inventory links identify existing filters to replace/delete and summary annotations to migrate. Other critical files:

- [ApiConfiguration.cs](../../../server/src/Api/ApiConfiguration.cs) — registration, serializer settings, Swagger UI, and document mapping.
- [Program.cs](../../../server/src/Program.cs) — explicit composition, environment gate, and endpoint/middleware ordering.
- [server project](../../../server/StepWise.Server.csproj), [core project](../../../core/StepWise.Core.csproj), [central packages](../../../Directory.Packages.props) — package changes.
- [integration fixture](../../../test/src/Integration/WebApplicationFactory.cs) — reuse randomized, disposable Aspire PostgreSQL and the existing test host; no new full-host/database harness.
- [auth integration tests](../../../test/src/Integration/AuthTest.cs) — neighboring test conventions. Add document tests in test/src/Integration/OpenApi.test.cs; put focused transformer tests beside implementation with the .test.cs suffix where useful.
- [AutoRest configuration](../../../ui/autorest.md), [snapshot](../../../ui/autorest.json), [generated client](../../../ui/src/client/gen), [client wrapper](../../../ui/src/client/StepWiseClient.ts) — contract verification and reviewed regeneration.
- [existing CI](../../../.github/workflows/build.yaml) — new integration tests join existing Debug .NET tests, UI tests, and Release publish; no separate migration CI job is planned.

The integration fixture starts a disposable database, sets environment Test, and removes hosted services. Debug compilation exposes docs there. Production exposure tests require a Release build; setting Production on a Debug host is insufficient. The [latest Vite work record](../2026-09-22-vite-upgrade/README.md) reports UI builds/tests passing, superseding earlier records of baseline UI build failures.

## Verification

### Automated contract checks

1. Anonymous document retrieval succeeds; document uses the 3.0 family and intended StepWise title/version metadata.
2. Complete operation coverage and stable, unique operation IDs/summaries relative to the fresh baseline.
3. Every reference resolves; shared apiVersion/orgId components, references, defaults, extensions, and client property behavior are retained.
4. All four uploads remain raw application/octet-stream binary bodies with the approved header shapes and no synthetic dto parameter.
5. Object-level comparisons cover representative enum, required/nullable, dictionary, arbitrary JSON, and custom-converted DTO shapes. Use JsonNode.DeepEquals or equivalent local patterns.
6. Focused versioning cases cover document separation, deprecated versions, default/unsupported versions, and version-neutral endpoints. Use synthetic cases where production endpoints do not exercise them.
7. Review regenerated client APIs and request parameter placement, not just OpenAPI validity. Keep AutoRest TypeScript 6.0.14, override the input with a captured document or discovered server URL, and avoid assuming localhost port 5000 in the worktree.

### Commands and manual checks

- `dotnet restore StepWise.sln -m:1`
- `dotnet test test/StepWise.Server.Test.csproj -m:1 --configuration Debug --filter FullyQualifiedName~OpenApi`
- `dotnet test StepWise.sln -m:1 --configuration Debug --no-restore`
- `dotnet build server/StepWise.Server.csproj -m:1 --configuration Release`
- `pnpm --dir ui build`
- `pnpm --dir ui test:run`
- `git diff --check`

Use the configured AutoRest executable with explicit input/output overrides for comparison, then the configured checked-in output for the approved regeneration. Preserve its pinned TypeScript extension version. Validate actual command availability before invocation.

Browser checks: Swagger UI loads its discovered version document; a representative JSON request works; upload controls render correctly; the application can sign in, select an organization, and upload through the regenerated client. Verify Release Development exposes docs/UI and Release Production does not serve them as OpenAPI/UI; account for the SPA fallback rather than asserting only a status code.

## Validation and review record

- Planning: read-only codebase research, package/API inspection, and upstream source/documentation review completed.
- User decision: official API-versioning integration and 7.x → 10.x upgrade approved.
- User constraint: individual approval required for contract corrections.
- Live Swashbuckle baseline: captured from an isolated Aspire run; the `1` document is byte-identical to the checked-in snapshot and the `v1` alias is an empty 200 document.
- AutoRest baseline: CLI 3.8.0/core 3.10.9 and TypeScript extension 6.0.14 completed; output is identical to the checked-in client.
- Restore: `dotnet restore StepWise.sln -m:1` passed.
- Debug OpenAPI integration tests: 6 passed. They cover anonymous retrieval, unique operation IDs, reference resolution, shared parameters, all upload contracts, focused custom schema shapes, legacy/discovered document separation, unsupported/default and version-neutral routing, and synthetic deprecated/sunset metadata.
- Focused transformer tests: 2 passed. They verify that generic marker/request finalization still runs without the bulk-response schema and that a document containing only a subset of feature schemas applies available compatibility adjustments without requiring unrelated components.
- Full Debug solution tests passed: server 45 passed/3 skipped, integration test project 12 passed, core 4 passed; prose has no tests.
- Release server build passed with 18 pre-existing warnings. Release OpenAPI integration tests passed (2/2), including a Release/Development host that serves the document/UI and a Release/Test production-equivalent host that does not expose either despite SPA fallback.
- UI verification passed: `pnpm --dir ui build` and `pnpm --dir ui test:run` (5 tests across 4 files). The build retained its existing browserslist and chunk-size warnings.
- AutoRest post-migration regeneration passed with the same baseline missing-type/bodyless-operation warnings. Fresh output is byte-identical to the checked-in generated client.
- Live manual checks through isolated Aspire passed for anonymous document access, the Swagger UI shell/config, application UI root, development sign-in, organization selection, and an authenticated generated-client JSON request. Swagger UI 5.32.7 returns 200 and configures exactly the `1` document at `/swagger/1/swagger.json`.
- The integrated browser could not attach to a new localhost page after repeated attempts. Equivalent HTTP/config checks confirm that Swagger UI loads the correct document; document tests confirm all four binary upload controls have the intended body/header inputs.
- An authenticated upload made through the regenerated [StepWiseClient](../../../ui/src/client/StepWiseClient.ts) reached the server with the expected binary body, `Content-Type`, `Content-Length`, `x-sw-filename`, version, and organization values, then returned 403. This is blocked by a pre-existing unrelated mismatch: [FileCreateHandler](../../../server/src/Files/Authorization.cs) handles `FileLisRequirement`, while [the file endpoint](../../../server/src/Files/Controller.cs) authorizes `FileCreateRequirement`. The migration does not alter authorization behavior.
- Follow-up paired requests confirmed that omitting `x-sw-filename` does not trigger automatic MVC validation for the complex header DTO. The work record's decision #1 evidence and recommendation account for this observed runtime behavior.
- `git diff --check` passed after the final implementation and work-record updates.
- Individual review outcomes: decision #1 (`x-sw-filename` required) approved, implemented, regenerated, and validated; decision #2 kept explicit caller-selected `Content-Type`; decision #3 kept required `Content-Length`; decision #4 kept the global organization header to preserve single-selected-tenant authentication context. Arbitrary JSON/custom-converter schemas and the legacy `v1` document remain exact baseline behavior, so no correction was proposed for them.
- Implementation review: all generator-induced document/client differences and every contract decision are recorded above; no approval remains outstanding.
- Review follow-up: removed the bulk-response early return from document finalization and made feature-specific schema adjustments conditional on their owning schemas. Companion `JsonNodeOptions` and `ResponseDto` schemas remain synthesized only with their owning JSON-node/bulk-response features, preserving the reviewed complete document while allowing reduced version documents. The focused transformer tests, all 6 OpenAPI integration tests, and the full Debug solution suite pass; no OpenAPI or generated-client contract changed.
- Test-scope review follow-up: retired the migration-only exact path count, exhaustive operation-ID/summary inventories, complete checked-in schema comparisons, and duplicate full legacy-document fixture. Their migration results remain recorded above. Ongoing tests retain document generation, metadata, unique operation IDs, reference resolution, shared client parameters, upload contracts, environment exposure, lightweight legacy URL separation, and explicit custom schema expectations. This cleanup changes no runtime document or generated client.
