# Approved plan: Upgrade RJSF and adopt .NET schema generation

Status: approved for implementation. The user requested a GPT-6.1 Sol implementation chat in the same session, followed by independent parent review. This document records the approved plan, not implementation completion or validation results.

Upgrade the three RJSF packages from **5.17.1 to 6.11.0**, and replace task-schema generation with .NET 10's `System.Text.Json.Schema.JsonSchemaExporter`. Preserve existing forms, saved task parameters, and the API contract. Remove custom plumbing where its useful behavior has a supported replacement. The user's cleanup preference was: "If they are no longer providing value.."

## Key design decisions

- **Keep the existing React Aria theme.** This upgrade does not require changing React or introducing a different component library.
- **Keep `propSchema` as a JSON-encoded string in the API.** Internally, represent schemas as `JsonNode` instead of the third-party schema type.
- **Use the schema features shared by .NET's exporter and RJSF's default AJV validator.** The current HTTP-request model fits that subset. RJSF does not fully support every draft-2020-12 rendering feature, so this work will not introduce a general dialect converter.
- **Preserve embedded `ui:*` annotations through a supported RJSF custom field.** Explicit `uiSchema` settings will take precedence. This makes overrides predictable and removes the dependency patch.
- **Keep schema customization local.** With only one generated task schema, titles, defaults, and placeholders can be applied directly after export. A new attribute framework would add little value.

## Phase 1 — Establish the behavior contract

### 1. Capture the existing HTTP-request form and its important behaviors

This blocks the backend and frontend migrations.

Cover:

- Camel-case property names; string HTTP methods; default method `GET`.
- Required method and URL, optional capture flags, and headers containing arrays of strings.
- Labels and placeholders, including header-value inputs.
- Header add, rename, remove, and multiple-value editing.
- Save, reset, reopen, readonly behavior, and server validation errors.
- Existing expression strings in parameters, without introducing stricter URL validation.

Add meaningful schema and form coverage using the existing test and Storybook patterns. Replace the placeholder annotation test rather than preserving it.

Record scope and progress in this work folder's `README.md`, and lessons and suggested follow-ups in `retro.md`.

## Phase 2 — Migrate backend and frontend

### 2. Replace backend schema generation

Depends on step 1; can run in parallel with step 3.

- Export the HTTP-request parameter type with the same serializer naming policy and enum converter used during execution.
- Initialize serializer metadata explicitly before export; the exporter freezes the serializer options.
- Use `TreatNullObliviousAsNonNullable` to avoid unwanted nullable roots and collection elements, while preserving explicitly nullable properties.
- Apply the existing titles, `GET` default, and placeholders to the generated schema locally.
- Derive required properties from the serialization contract. Test missing values separately from explicit nulls.
- Change registry and plugin-host schema parameters to `JsonNode`.
- Preserve the task-list response shape and serialization behavior.

### 3. Upgrade RJSF and adapt the custom theme

Depends on step 1; can run in parallel with step 2.

Upgrade `@rjsf/core`, `@rjsf/utils`, and `@rjsf/validator-ajv8` together using pnpm.

Adapt the custom theme to v6:

- Replace obsolete ID and array-item APIs with `fieldPathId` and the current item/button props.
- Update dictionary rename/remove callbacks.
- Preserve React Aria controls, accessible names, readonly states, and error presentation.
- Replace the package patch with a `fields.SchemaField` wrapper that resolves the current schema, combines its UI annotations with explicit UI settings, and delegates to the captured upstream default field.
- Avoid mutating caller-owned schema/UI objects. Put header-item placeholders on the item schema explicitly rather than relying on accidental array annotation propagation.
- Remove the unused annotation traversal utility once the wrapper covers its intended behavior.

### 4. Fix settings change handling

Depends on step 3.

RJSF 6 emits array structural changes without a field ID. The current task, approval, and prompt settings discard such events.

Replace the ID guard with actual form-data comparison. Ensure user changes reach application state, while initial/default reconciliation does not falsely mark the form dirty. Verify optional arrays remaining absent until edited.

## Phase 3 — Integrate and remove superseded dependencies

### 5. Make schema composition reference-safe

Depends on steps 2–4.

The task editor currently embeds the task schema under `properties.parameters` and hoists only `$defs`. The .NET exporter can reference inline schemas using root-relative pointers.

- Compose a cloned task schema under `parameters`.
- Rebase local schema references to that location, including root references and references into definitions.
- Traverse schema locations without rewriting values inside defaults or examples.
- Test a repeated nested type and escaped JSON-pointer names.
- Verify `liveOmit` and `omitExtraData` preserve dictionary entries and saved parameters.

### 6. Remove code that no longer provides value

Depends on successful integration.

- Remove `JsonSchema.Net` and `JsonSchema.Net.Generation` references from core, runner, and central package management.
- Remove the custom keyword converter/registration machinery and obsolete generation attributes.
- Remove the RJSF patch and its pnpm registration.
- Keep independently used JSON-path/pointer libraries.
- Update the core project's Release exclusion to cover new lowercase `.test.cs` files; its current pattern only matches `.Test.cs`.

## Relevant files

All paths below are relative to this document; the workspace root is `/home/greg/projects/stepwise.worktrees/upgrade-rjsf-json-schema-plan`.

| Files | Planned changes |
| --- | --- |
| [HttpReq.cs](../../../core/tasks/src/HttpReq.cs) | Native export, serializer configuration, local schema annotations |
| [Base.cs](../../../core/tasks/src/Base.cs) | Registry and plugin schema types |
| `core/tasks/src/jsonschema/UIPlaceholderKeyword.cs` | Remove superseded keyword infrastructure |
| [Controller.cs](../../../server/src/Orchestration/Controller.cs) | Preserve task-list serialization contract |
| [SchemaForm.tsx](../../../ui/src/components/SchemaForm/SchemaForm.tsx), [SchemaForm.css](../../../ui/src/components/SchemaForm/SchemaForm.css) | RJSF v6 theme APIs and annotation wrapper |
| [SchemaForm tests](../../../ui/src/components/SchemaForm/SchemaForm.spec.ts), [stories](../../../ui/src/components/SchemaForm/SchemaForm.stories.tsx) | Contract and interaction coverage |
| [TaskStepSettings.tsx](../../../ui/src/screens/shell/pageContent/rightPanel/stepSettings/TaskStepSettings.tsx), [settings folder](../../../ui/src/screens/shell/pageContent/rightPanel/stepSettings), [Tasks.ts](../../../ui/src/stores/Tasks.ts) | Schema composition and change handling |
| [UI package manifest](../../../ui/package.json), [root manifest](../../../package.json), [lockfile](../../../pnpm-lock.yaml) | Coordinated dependency upgrade and patch removal |
| [Core project](../../../core/StepWise.Core.csproj), [runner project](../../../runner/StepWise.Runner.csproj), [central packages](../../../Directory.Packages.props) | Dependency cleanup and test exclusion |

## Verification and completion criteria

1. **Backend:** use xUnit and deep JSON comparisons for the exported schema, required/null behavior, serializer round trips, and registry/API serialization.
2. **Frontend:** validate the actual exported fixture with AJV; test reference composition, annotation precedence, dictionary preservation, and changes without IDs.
3. **Commands:** run `dotnet test core/StepWise.Core.csproj -m:1`, the relevant server tests, `pnpm --dir ui test:run`, `pnpm --dir ui build`, and `pnpm --dir ui build-storybook`. Build core and runner in Release. Use `-m:1` on dotnet commands.
4. **Browser:** execute the HTTP-request form interactions, then smoke-test approval/prompt settings, authentication errors, secret textareas, and page rename—all use the shared form.
5. **Finish:** confirm existing task parameters survive edit/save/reopen, obsolete packages and patch registrations are gone, and record validation and follow-ups.

Excluded: OpenAPI regeneration changes, database migrations, new task types, expression-editor redesign, and arbitrary draft-2020-12 support.

## Research details supplied with the handoff

- The HTTP-request task is the only schema generator found. `JsonOptions.Default` is also used by task execution; the initial options lack an explicit metadata resolver.
- RJSF 6.11.0 array templates use current item/button props such as `buttonsProps` and `onRemoveItem`; additional-property templates use `onKeyRename`, `onKeyRenameBlur`, and `onRemoveProperty`. Let the installed types guide the precise migration.
- Capture the default field once through `getDefaultRegistry().fields.SchemaField`. Resolve effective schema through `registry.schemaUtils.retrieveSchema`. Delegate to the captured default, not the wrapper registered under the same name.
- The old patch differs across entrypoints: bundled ESM/CJS copy only current-node annotations; the `lib` patch additionally propagates annotations to array items. Do not mechanically preserve that inconsistency.
- The original annotation utility is imported but unused by task settings; it has incorrect array argument passing and no reference resolution. Its test is a placeholder.
- Task, approval, and prompt settings all have the no-ID event guard. The shared step settings file also has unused templates referring to removed ID APIs; remove dead code where appropriate.
- The task store parses `propSchema` as a JSON string and sets the root title to “Parameters.”
- The runner has unused `Json.Schema` imports as well as package references to remove.
- Existing frontend tests cover server error path mapping, not complete form behavior. Existing Playwright tests do not cover task settings.
- Read the relevant Aspire skill before application lifecycle operations, and the Playwright README for attach-only execution against the public UI URL. Storybook compilation alone is not browser interaction validation.
- Implementation should report meaningful deviations, validation results, and actual blockers. Parent review is requested after implementation; no commit, push, or PR was requested.

## Upstream references

- [RJSF v6 migration guide](https://rjsf-team.github.io/react-jsonschema-form/docs/migration-guides/v6.x%20upgrade%20guide/)
- [Supported custom SchemaField hook](https://rjsf-team.github.io/react-jsonschema-form/docs/advanced-customization/custom-widgets-fields/#custom-schemafield)
- [RJSF validator and dialect guidance](https://rjsf-team.github.io/react-jsonschema-form/docs/usage/validation/#ajvclass)
- [.NET exporter implementation](https://github.com/dotnet/runtime/blob/v10.0.0/src/libraries/System.Text.Json/src/System/Text/Json/Schema/JsonSchemaExporter.cs)
