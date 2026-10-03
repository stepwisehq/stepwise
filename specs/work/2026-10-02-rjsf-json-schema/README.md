# RJSF and .NET JSON Schema upgrade

Status: implemented, validated, and independently reviewed; no actionable findings.

Started: 2026-10-02. Approved scope: [approved plan](./approved-plan.md).

## Scope and implementation

- Upgrade all three RJSF packages from 5.17.1 to 6.11.0; retain React Aria controls.
- Export HTTP request parameters with .NET 10, using execution serializer metadata, camelCase naming, and string enums. Apply editor annotations locally.
- Carry `JsonNode` through task registration, retaining the API's JSON string `propSchema` contract.
- Replace the dependency patch with the supported custom `SchemaField` hook. Explicit UI settings override embedded annotations without modifying inputs.
- Rebase task-local references beneath `properties.parameters`, without rewriting defaults/examples.
- Handle settings changes without field IDs; compare against RJSF defaults to avoid initialization dirtiness and keep optional arrays absent.
- Remove obsolete schema packages, keyword machinery, annotation traversal, and dead v5 templates. Keep JSON path/pointer dependencies.

## Phases

1. Contract: shared HTTP schema fixture, exporter/serializer tests, AJV validation, browser editor stories.
2. Migration: backend generation and registry, frontend theme and callbacks, change comparison.
3. Integration: embedded references, dependency cleanup, builds and behavioral browser verification.
4. Independent review: parent session after completion.

## Validation so far

| Check | Result |
| --- | --- |
| `dotnet test core/StepWise.Core.csproj -m:1` | 14 passed |
| `dotnet test server/StepWise.Server.csproj -m:1` | 82 passed, 3 existing skips |
| `pnpm --dir ui test:run` | 53 passed, 1 existing skip |
| `pnpm --dir ui build` | Passed |
| `pnpm --dir ui build-storybook` | Passed |
| Core and runner Release builds, with `-m:1` | Passed; lowercase tests excluded |
| Playwright typecheck and lint | Passed; 6 existing warnings in page tests |
| Storybook component browser suite | 8 passed |
| Live application smoke checks | 5 passed |
| Diff whitespace and obsolete dependency/reference checks | Passed (accounting for existing CRLF files) |

The component suite verifies header entry/value add, edit, rename and remove; method selection; capture flags; GET reconciliation without dirty state; optional values staying absent; expressions; save/reset/reopen; required URL errors; readonly controls; prompt/approval settings; and the actual secret creation textarea. Frozen-input render tests exercise referenced/nested/array/dynamic annotations, both combinators, explicit annotation precedence, root submit labels, and server field errors. AJV consumes the same fixture that xUnit compares to the actual native export. Reference tests cover repeated nested objects, root references, definitions, escaped pointer names, and preservation of defaults/examples.

Live checks used the isolated Aspire public UI and connected Storybook endpoints: development login/reload, registration validation errors, page rename with API/reload persistence, secret textarea smoke, and task-list API schema/string contract. The application stack and standalone Storybook were stopped after verification. Semantic search was disabled through a validation-only environment override because its separately configured embeddings resource was unhealthy; no application configuration was changed.

## Limits and follow-ups

- Schema generation intentionally stays within the shared rendering/validation subset; no general draft-2020-12 converter was introduced. Reference rebasing handles native exporter root/JSON-pointer fragments; external references remain unchanged.
- Required-member deserialization and nullability remain distinct: the existing serializer accepts an explicitly null URL, while the generated form schema rejects it. Tests document both without tightening execution behavior.
- Invalid password login returns 401 and the existing global authentication policy logs out/remounts the login form, losing its local error. This was observed during smoke testing and is unrelated to the schema migration; registration verifies the shared form's server-error display. Consider a separate authentication follow-up.
- Task save/reset/reopen interaction coverage uses the actual task settings component and stores, alongside live task API checks and backend parameter deserialization. It does not create and execute an HTTP workflow against a remote target.
- Existing .NET warnings, UI chunk-size/sourcemap warnings, and test skips remain.

See [retrospective](./retro.md) for implementation lessons.

## Review

Implementation owner: child implementation chat. Independent parent review completed on 2026-10-02 with no actionable findings and no source edits by the reviewer. The review covered all modified/new source, tests/stories, dependency changes, and work records against the approved plan.

Independent validation:

- 10 `HttpReqSchemaTests` passed.
- 21 frontend SchemaForm/util tests passed.
- Existing static Storybook component browser suite passed all 8 tests on temporary localhost:6017.
- An additional Playwright scenario confirmed header name `X.Trace/a~b` and multiple values persist through save/reopen.
- Removed schema dependencies/patch APIs and CRLF-aware diff whitespace checks passed.

Browser coverage remains component/store interactions plus the implementation's recorded live API smoke, without remote HTTP workflow execution. No implementation follow-up was required. No commit, push, or PR was created.
