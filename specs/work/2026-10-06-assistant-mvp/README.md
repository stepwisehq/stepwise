# Assistant MVP

Status: complete. The development stack is running for user evaluation.

## Scope

- Microsoft Agent Framework runs a request-scoped chat agent, exposed through the official AG-UI SDK.
- assistant-ui provides the React runtime, streamed messages, composer, cancellation, and frontend tool execution.
- Reuse the existing `search_pages` and `get_page` tool implementations with the signed-in user's permissions.
- Frontend tools inspect app context, open a page, and switch workspaces. The user explicitly chose context and navigation only; no authoring or workflow execution.
- Aspire optionally runs pinned vLLM and Qwen3.5-4B with a persistent model cache,
  or connects to a shared model endpoint across isolated worktrees.
- Ephemeral conversation history; no database changes, additional MCP connection, or conversation service.

## Phases

1. Inspect framework APIs and existing page/store capabilities — complete.
2. Implement backend, frontend, and model resource — complete.
3. Build and run targeted tests — complete (2 backend, 3 frontend).
4. Validate model tool calls and browser navigation — complete.
5. Record outcomes and review — complete.
6. Simplify shell and utility-bar integration following user review — complete.
7. Support a shared development model endpoint — complete.

## Validation

- Server build passes.
- Frontend production build passes.
- Three frontend navigation tests pass.
- Two backend transport/access tests pass.
- The existing 23 OpenAI embedding-client tests pass after upgrading the shared OpenAI SDK.
- Live Qwen3.5-4B validation passed on the RTX 5070 Ti through vLLM: frontend context, switching workspaces, backend page search/read, and opening the returned page across workspaces.
- Browser checks passed for stopping a response, preserving chat while hidden and navigating, clearing history with New chat, and sending a fresh message after reset. No browser page errors occurred.
- Live testing caught and resolved optional null AG-UI fields rejected by the JavaScript client, and conversation loss when workspace navigation temporarily unmounted the shell.
- The user installed the system NVIDIA Container Toolkit through apt. Rootless Docker was restarted to discover the new system CDI directory. The model is cached and healthy; semantic search was disabled for this validation run, so page search used its keyword path.
- Frontend typecheck, targeted lint, and diff whitespace checks pass.
- AppHost build and five focused hosting checks pass, covering external assistant
  configuration, local model lifetime/ports, and existing PostgreSQL isolation.
- Cleanup validation: all 13 focused assistant/workspace unit tests pass, along with
  the existing document and runbook login-to-creation browser journeys.
- A deterministic browser regression exercises a frontend workspace tool call and
  its continued response, verifies that the shell and main content DOM remain mounted,
  and checks conversation/draft retention across hiding, read/write mode changes, back/forward navigation,
  and New chat. Model responses are stubbed; the UI, tool runtime, and workspace API are real.

## Review cleanup

- The shell only composes layout. Assistant enablement, visibility, session identity,
  and utility-bar registration live in the assistant feature, with normal static imports.
- Restored the shell exactly to its original code. MainContent owns the content-area
  container and places the assistant alongside the selected screen. The shell's existing
  MainContent key preserves it across mode changes; no separate shell stylesheet is needed.
- The utility bar renders registered entries. It has no assistant imports or props;
  action entries support their supplied labels/icons and disclosure accessibility attributes.
- Removed the workspace-ID mismatch guard introduced in the October 2 page-creation fix.
  Existing route synchronization remains in the wrapper, and there is no readiness prop
  or content gate. Workspace changes preserve both the shell and main content.

## Review and limits

The AppHost accepts `Assistant:Endpoint` without starting another model container.
Without an endpoint, normal runs own a persistent model on an unproxied port 8000;
isolated runs retain a temporary model on an allocated port. The main README development instructions
document one owning checkout and isolated consumers. Hosting checks inspect the
Aspire model without allocating another GPU instance; the existing evaluation
stack was left running with its original configuration.

The integration uses the framework's streaming and tool execution APIs, existing
authorization and stores, five focused unit/integration tests, and one browser regression. No conversation persistence,
authoring tools, database changes, or separate MCP transport were added. The 4B
development model completed the tool flows but did not consistently follow the
requested answer length or include citation links. Treat answer quality as an
evaluation area when trying the MVP. Automated access checks cover organization
boundaries; live organization switching was not exercised.

See the [feature guide](../../../server/src/Assistant/README.md) for configuration and constraints.
