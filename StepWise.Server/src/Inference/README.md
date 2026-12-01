# Inference

Inference owns configuration-backed provider connections, model definitions,
generation defaults, startup validation, and resolving `IChatClient` instances.
Assistant owns its selected default, instructions, tools, and conversation behavior.
AppHost owns local containers, model revisions, GPU settings, and startup.
There is no database or settings UI in this version.

## Configuration

`Inference:Connections` maps application IDs to an API kind, endpoint, and optional
API key. The supported API kind is `OpenAIChatCompletions`; endpoints include the
provider's API base path, such as `/v1` or OpenRouter's `/api/v1`. An omitted key uses
`local` for unauthenticated local servers. Supply real credentials through .NET
configuration or secrets; they never go to the browser.

`Inference:Models` maps stable application IDs to a connection ID, upstream
`ModelId`, `DisplayName`, and optional `Generation` defaults (`Temperature`, `TopP`,
`MaxOutputTokens`). Multiple models can use one connection. Assistant references an
application model ID through `Assistant:DefaultModel`, separate from the provider's
upstream model ID. Configuration IDs are case-insensitive.

All configured connections and models are validated at startup, including when
Assistant is disabled. An enabled assistant must select a configured model.
Generation values are defaults: explicit request values take precedence, while
the upstream model remains fixed by the configured selection.

Inference chat clients are singleton services. Assistant agents and tools are
request-scoped. Options are captured at startup through `IOptions`; **restart after
changing connections, models, or assistant settings**, even though local JSON files
are loaded with change detection enabled.

## Local settings and OpenRouter

Both [AppHost](../../../StepWise.AppHost/AppHost.cs) and
[server](../Program.cs) load optional `appsettings.Local.json` from their project
directory. The file is ignored by Git and excluded from publishing. Local settings
override standard app settings; `SW_` environment variables and command-line values
override local settings. Normal .NET configuration and user secrets are also
available; keep a credential in one source to avoid competing values.

For Aspire development, place this configuration in
`StepWise.AppHost/appsettings.Local.json`. AppHost forwards configured `Inference`
and `Assistant` values to the server in run mode. For a standalone server, use
`StepWise.Server/appsettings.Local.json` instead.

```json
{
  "Inference": {
    "Connections": {
      "openrouter": {
        "ApiKind": "OpenAIChatCompletions",
        "Endpoint": "https://openrouter.ai/api/v1",
        "ApiKey": "YOUR_OPENROUTER_API_KEY"
      }
    },
    "Models": {
      "qwen-openrouter": {
        "Connection": "openrouter",
        "ModelId": "qwen/qwen3.5-4b",
        "DisplayName": "Qwen on OpenRouter"
      }
    }
  },
  "Assistant": {
    "Enabled": true,
    "DefaultModel": "qwen-openrouter"
  },
  "LocalModel": {
    "Enabled": false
  }
}
```

Replace `ModelId` with an available OpenRouter model that supports tools. To keep
the key out of the file, omit `ApiKey` and supply
`SW_Inference__Connections__openrouter__ApiKey` or user secrets in the corresponding
project. Existing `Assistant:Endpoint`, `Assistant:Model`, and `Assistant:ApiKey`
settings have moved to named Inference entries.

## Local Qwen

[Server defaults](../../appsettings.json) define connection `local` and model
`qwen-local` with temperature 0.7, top-p 0.8, and 2,048 output tokens. Assistant is
disabled by default and selects `qwen-local` when enabled. An external endpoint
for that connection can share one hosted model across worktrees.

Set AppHost's `LocalModel:Enabled=true` to start its pinned vLLM/Qwen resource.
AppHost supplies the resource endpoint to `Inference:Connections:local:Endpoint`
and waits for the model. Hosting is independent of assistant enablement or model
selection. See the [assistant guide](../Assistant/README.md#local-development) for
GPU setup and the [main README](../../../README.md#assistant-development) for
owning and sharing a model instance.

## Direction

Keep available models and access separate from feature defaults. Later work can
add a model picker, persisted organization/workspace defaults, and UI-managed
connections alongside read-only configuration entries. Scoped defaults should
inherit deployment → organization → workspace, where unset inherits and false
explicitly disables. Workspace restrictions can narrow organization access, never
expand it. When policies become scoped, handle conversations retained across
workspace navigation explicitly.
