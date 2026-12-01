# Assistant

An experimental assistant for finding published knowledge, navigating StepWise, and
editing text in the open document.
Open **Assistant** in the bottom utility bar. It can search/read published pages,
inspect the current page and workspace, open a page in reading mode, and switch
workspaces. In Edit mode it can insert, replace, or delete document text through
the normal editor. It cannot publish content or execute workflows.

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

Frontend tools delegate to [existing stores](../../../StepWise.UI/src/stores/) and the
normal authorized API. Navigation resolves real pages/workspaces before changing
the screen, honors cancellation, and rejects an organization switch during lookup.
No arbitrary URL navigation is exposed. Published page bodies remain server-side tool
results. The experimental editor context tool also exposes the open working document
(including unpublished text) to the assistant model.

### Experimental editor tools

Assistant requests enable provider-side strict tool schemas through the OpenAI
adapter's `strict` option. Local argument, range, and editor-context validation
still applies. Providers must support strict function schemas to enforce them
during generation.

AGUI 1.0.0 replaces client tools with result-returning functions on continuations,
losing their original descriptions and parameter schemas. The assistant restores
that metadata while retaining the SDK's approval and invocation behavior, so later
calls in the same conversation keep the same tool contract.

- `get_editor_context` reads the live Tiptap/ProseMirror state: cursor/selection,
  selected text, cursor ancestor positions, and a flat document node list with
  types, attributes, text/marks, and ranges. Node `from`/`to` covers the node itself;
  `contentFrom`/`contentTo` covers its contents. Positions are ProseMirror offsets.
- `replace_document_text(contextId, from, to, text)` is a general range operation:
  insert at equal positions, delete with empty text, or replace a range with literal
  text. The model chooses the range; there are no heading-specific operations.
  It can edit away from the cursor and across block boundaries using normal
  ProseMirror replacement behavior. Text is not interpreted as Markdown or HTML.
  Position arguments must be JSON integers; numeric strings are rejected.
  Inserting at `document.size`
  creates a trailing text block through normal ProseMirror fitting; no leading
  newline is needed. Newlines in literal text do not split existing blocks.

The editor cache tracks formatting and containing nodes; exact positions come from
live editor state. ProseMirror retains its selection when focus moves to chat.
Each context read returns an opaque token for that editor/document/selection.
The edit rejects a stale token, changed document or selection, inactive editor,
read/execute mode, invalid range, or cancelled run. Read context again after an edit.

Edits dispatch normal transactions, so existing collaboration and persistence handle
them. Each edit is isolated in undo history; focus stays in chat. A successful tool
result confirms a local transaction, not a server save or publication. Existing
editor save errors still apply. This POC supports literal text edits; it does not
add tools to create arbitrary rich-text structures or change node attributes.
The full node list is returned without truncation, so large documents can exceed
the development model's context window.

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
- In Edit mode, place the cursor in a heading and ask “Change this heading to Recovery procedure.”
- Select words and ask “Replace the selected text with restart the service.”
- Ask for a text replacement elsewhere in the document; check the range and undo in the editor.
- Stop a response; start a new chat; switch organizations and confirm the prior chat clears.

The focused automated checks cover the AG-UI backend tool stream, authentication,
organization access, authorized frontend navigation, stale organization results,
and cancellation. Existing page-tool tests own their content and permission behavior.
Live validation also covered workspace/page navigation, hiding/reopening the panel,
stopping a response, and resetting the conversation. The 4B model can be verbose and
omit citation links despite its instructions; model answer quality remains experimental.

The live editing checks are opt-in and use the configured shared model. After
starting the isolated app with `SW_Inference__Connections__local__Endpoint` pointing
to that instance and `Assistant:DefaultModel=qwen-local`:

```bash
STEPWISE_UI_ORIGIN=<ui-origin-from-aspire-describe> STEPWISE_ASSISTANT_LIVE=true \
  pnpm --dir StepWise.Playwright exec playwright test tests/assistant-live.spec.ts
```

These checks exercise cursor-based editing, selected text, and a range elsewhere
in the document. They record assistant requests and panel text for diagnosing model
behavior separately from the deterministic tool/browser tests.
