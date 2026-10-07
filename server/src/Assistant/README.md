# Assistant

An experimental assistant for finding published knowledge and navigating StepWise.
Open **Assistant** in the bottom utility bar. It can search/read published pages,
inspect the current page and workspace, open a page in reading mode, and switch
workspaces. It cannot edit pages, publish content, or execute workflows.

## Local development

Use an NVIDIA GPU with Docker CDI support and the system-installed
[NVIDIA Container Toolkit](https://docs.nvidia.com/datacenter/cloud-native/container-toolkit/latest/cdi-support.html).
The `nvidia-container-toolkit-base` package is sufficient for CDI. On WSL, generate
the specification after installing the package:

```bash
sudo env LD_LIBRARY_PATH=/usr/lib/wsl/lib nvidia-ctk cdi generate --mode=wsl --output=/etc/cdi/nvidia.yaml
```

Regenerate it after a Windows GPU driver update. The resource explicitly selects
`nvidia.com/gpu=all`, avoiding ambiguous GPU-vendor autodetection on mixed hardware.
If rootless Docker was already running before the system CDI directories existed,
restart it once with `systemctl --user restart docker` so its mount namespace can
see them. This interrupts existing containers.
On native Linux, use the toolkit's automatic CDI refresh service instead.

The default configuration targets a
16 GB GPU, reserves 75% of GPU memory, uses a 16,384-token context, and serves at
most two sequences. The first run downloads the vLLM image and model weights;
subsequent runs reuse the Docker image and `stepwise-assistant-models` volume.

See [Assistant development in the main README](../../../README.md#assistant-development)
for startup commands, sharing one model across isolated worktrees, and stopping the
model to release GPU memory. Initial download/loading can take several minutes;
inspect progress with `aspire logs assistant-model --apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive`
from the owning checkout.

[AssistantResource](../../../StepWise.AppHost/AssistantResource.cs) pins vLLM
`v0.31.0`, the official `Qwen/Qwen3.5-4B` model revision, and its tool-call parser.
Thinking is disabled for responsive chat; vision is disabled to conserve memory.
This model resource is local/run-mode only and is disabled unless explicitly enabled.

### Model configuration

[Inference](../Inference/README.md) owns named provider connections, model definitions,
generation defaults, validation, and chat clients. Assistant selects one of those
models with `Assistant:DefaultModel` and is enabled with `Assistant:Enabled`.
Use the Inference guide's OpenRouter example in `appsettings.Local.json` in the
AppHost or server directory. These optional local files are ignored by Git and
excluded from publishing. Restart after changing inference or assistant settings.

AppHost hosts the pinned local Qwen container only when `LocalModel:Enabled=true`.
It supplies that resource's endpoint to `Inference:Connections:local:Endpoint`.
The server's default configuration defines `qwen-local` with the Qwen generation
settings. Selecting an external model does not require local GPU hosting.

## Boundaries

[AssistantFeature](AssistantFeature.cs) owns default model selection, instructions, the agent,
and `/api/assistant`. GET reports enablement; POST streams AG-UI events. Both
require a signed-in, non-anonymous user. POST also checks access to the organization
selected through the existing `x-sw-org-id` header before calling the model.

The agent directly wraps [the existing page tools](../Pages/Mcp/) as AI functions.
Their request-scoped services retain the current user's authorization and organization;
MCP's independently configured fixed account is not involved, and MCP need not be
enabled. Backend tool calls run sequentially because they share an EF Core context.

The endpoint uses AG-UI's `ToChatRequestContext` and `AsAGUIEventStreamAsync`
with Agent Framework's streaming API. `MapAGUIServer` captures an agent at route
registration time, so using those SDK primitives here keeps the agent and page tools
request-scoped without custom event serialization or a service-locator agent wrapper.
AG-UI event JSON omits null optional fields because the JavaScript client rejects
them; this serialization adjustment is scoped to the AG-UI SDK's types.

Frontend tools delegate to [existing stores](../../../ui/src/stores/) and the
normal authorized API. Navigation resolves real pages/workspaces before changing
the screen, honors cancellation, and rejects an organization switch during lookup.
No arbitrary URL navigation is exposed. Page bodies remain server-side tool results;
frontend context contains only screen/page/workspace metadata.

The panel retains history while hidden and while navigating within an organization.
The frontend assistant feature owns enablement and visibility and registers its action
with the existing utility-bar store. MainContent places the panel alongside the selected
screen; neither workspace navigation, mode changes, nor hiding the panel unmounts its runtime.
A reload, new chat, user change, or organization change starts fresh. The server
stores no conversations; the client submits its transcript on each run. Large
conversations or pages can exceed the development model's context window; start a
new chat in that case. This MVP does not summarize or persist chat history.

## Validation prompts

- “Find the page about development setup and summarize it.” — search and read before answering.
- “What page am I looking at?” — current frontend context.
- “Open that page.” — frontend navigation and a subsequent answer.
- “Switch to the Operations workspace.” — resolve an accessible workspace and navigate.
- Stop a response; start a new chat; switch organizations and confirm the prior chat clears.

The focused automated checks cover the AG-UI backend tool stream, authentication,
organization access, authorized frontend navigation, stale organization results,
and cancellation. Existing page-tool tests own their content and permission behavior.
Live validation also covered workspace/page navigation, hiding/reopening the panel,
stopping a response, and resetting the conversation. The 4B model can be verbose and
omit citation links despite its instructions; model answer quality remains experimental.
