# Configuration-backed Inference and local settings

Status: complete.

## Scope

- Add optional, Git-ignored local settings to AppHost and server.
- Separate named provider connections and available models from assistant selection.
- Support OpenAI-compatible chat completions with typed startup validation.
- Move Qwen generation defaults into configuration; preserve scoped agents/tools.
- Keep local model hosting in AppHost and make it explicitly enabled.
- Document OpenRouter setup and restart requirements. No settings UI or database.

## Phases

1. Inspect assistant registration, local hosting, and existing feature conventions — complete.
2. Add Inference, local file loading, and AppHost configuration forwarding — complete.
3. Update tests and configuration documentation — complete.
4. Validate behavior and review the final diff — complete.

## Validation

- `dotnet test server/StepWise.Server.csproj -m:1 --no-restore --filter 'FullyQualifiedName~InferenceTests'`: 13 passed.
- `dotnet test test/StepWise.Server.Test.csproj -m:1 --no-restore --filter 'FullyQualifiedName~Assistant'`: 6 passed.
- Real HTTP completion requests verified connection credentials, model selection,
  generation defaults, explicit overrides, and unchanged caller options.
- Isolated Aspire startup with temporary AppHost and server local JSON settings:
  server and UI healthy, server `/health` returned 200, `/api/assistant` returned
  401 for an unauthenticated request, and no GPU model container was started.
- AppHost's configured model selection overrode the server's local default through
  `SW_` configuration forwarding.
- Git ignored both temporary local files. MSBuild item evaluation confirmed
  `CopyToPublishDirectory=Never` for server Content and AppHost None items.
- Stopped the isolated AppHost and removed temporary validation settings, including build copies.
- Prepared an ignored AppHost local settings file for the user to fill in directly.
  The user supplied OpenRouter credentials and selected `z-ai/glm-5.3-flash`; the
  local file remains uncommitted and excluded from publishing.
- `git diff --check` passed. Existing unrelated compiler warnings remain.
- After the user supplied credentials, verified the configured Inference client
  against OpenRouter: 15 streaming updates and one requested `connection_check`
  tool call from `z-ai/glm-5.3-flash`. No credential values were printed.
- Repeated isolated Aspire startup with the actual local configuration: server,
  PostgreSQL, and SMTP healthy. Stopped the temporary validation instance.

## Review

Reviewed ownership boundaries, keyed singleton client disposal through DI, scoped
assistant agents/tools, startup validation, restart-only options, configuration
forwarding, and documentation. No provider framework, database, or settings UI was
introduced. Local hosting now uses an explicit `LocalModel:Enabled` switch; legacy
assistant endpoint/model/key settings are replaced by Inference entries.

## Review feedback

- Hosting tests now use a fixture-owned empty content root and the Test environment
  through Aspire's testing-builder hook. Developer local JSON and user secrets
  cannot add entries to the strict forwarding assertion. Verified with the user's
  OpenRouter settings still present.
- Removed the manually primed options-cache test because it exercised the framework
  caching contract rather than application startup.
- Revalidated 13 Inference tests and 6 Assistant/hosting tests in a separate output
  directory; the user's running server and UI remained healthy.
