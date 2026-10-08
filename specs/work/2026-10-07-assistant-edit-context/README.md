# Assistant document context and editing POC

Status: complete — POC implemented and evaluated; live-model limitations recorded below.

## Scope

Expose general document context and basic text editing to the existing assistant.
Changing a heading at the cursor is a validation scenario, not a dedicated tool.
Keep the model responsible for choosing the target range, including when evaluating
the smaller Qwen development model.

## Phases

1. Inspect editor context, collaboration, and assistant registration — complete.
2. Add general context and range-edit primitives — complete.
3. Validate tool behavior and the browser integration — complete.
4. Evaluate the live Qwen model and review the final diff — complete.

## Design

- `get_editor_context`: selection/cursor, ancestor positions, and document nodes with
  types, attributes, marks, text, node ranges, and content ranges.
- `replace_document_text`: opaque context token, `from`, `to`, and literal `text`.
  Equal bounds insert; empty text deletes; other calls replace the range.
- Read live ProseMirror state instead of extending the formatting/containing-node cache.
- Use normal transactions and collaboration; isolate each edit in undo history.
- Require the active editor in Write mode and fresh document/selection context.
- Scope excludes publishing, workflow execution, new rich-text structure/formatting
  APIs, full-document patch engines, and model-specific edit shortcuts.

## Validation

- Focused assistant tool suite: 26 passing tests.
- Frontend TypeScript and production build: pass; existing bundle-size and Tailwind sourcemap warnings remain.
- Playwright TypeScript and targeted ESLint: pass (the opt-in live suite has skip/conditional lint warnings).
- Deterministic browser checks: both pass. AG-UI context/edit round trips retain
  the cursor after focusing chat, preserve heading structure and other paragraphs,
  support undo/redo, and persist through manual publication and reload. Existing
  assistant navigation/mode/history regression also passes.
- Qwen3.5-4B, using the existing shared vLLM container: 2 of 3 live scenarios pass.
  Heading-at-cursor and selected-text replacement succeed. Replacing `Keep` with
  `Retain` elsewhere fails: expected `Retain this paragraph.`, received
  `Retain this paragraph. this paragraph.` The model reports success despite the
  duplicated text. This is an observed model limitation, not a tool regression;
  the generic range operation is retained without special-case model shortcuts.
- `assistant-live.spec.ts` is opt-in with `STEPWISE_ASSISTANT_LIVE=true`; it records
  request transcripts and panel text. The failed scenario remains a useful model
  evaluation and is excluded from normal deterministic test runs.
- Reviewed the final diff and checked whitespace. No editor schema, persistence,
  collaboration protocol, AppHost model, or GPU resource changes.

## Running playground

The app is intentionally left running at <https://localhost:45817> at the user's
request. A small sample page is available at
<https://localhost:45817/1/9/01a11502-1f53-77c3-be39-336acf8b121d>.
Sign in with the Development persona, enter Edit mode, place the cursor or select
text, then open Assistant.

Initial Qwen evaluation connected to the already-running shared model endpoint
`http://127.0.0.1:32771/v1`; no additional model instance was started. The README's
`8000` example was unavailable; Docker's existing container mapping identified the
live endpoint. Only this worktree's app was restarted to configure that connection.
The app database is isolated and disposable; the shared vLLM container was left alone.

## Review

The tool contract was revised following user feedback to use general document ranges.
The same operation handles headings, selected text, insertion, deletion, remote ranges,
and replacements spanning multiple blocks. Model reliability is evaluated separately
from deterministic editing behavior.

## Partial-selection investigation

Follow-up browser exercise after a user reported trouble changing part of a heading:

- The original live selection scenario selected the entire heading, so its success
  was not evidence for partial-selection reliability.
- A fresh Edit-mode conversation successfully changed only `Recovery` in
  `Recovery procedure` to `Incident`. Captured context reported `from: 1`, `to: 9`,
  and selected text `Recovery`; Qwen used that exact range and the edit returned
  `applied: true`. Focusing the composer preserved the editor selection.
- A separate read-mode check on the playground reported `editable: false` and an
  empty selection. Qwen nevertheless attempted to replace an unrelated paragraph.
  The edit tool rejected it as read-only, and Qwen then explained the mode requirement.
- These observations distinguish working selection transport from model interpretation
  and mode errors. They do not identify the cause of the user's exact exchange,
  whose conversation transcript was not available.
- No production behavior or shared-model configuration changed during this diagnosis.

## Rebase onto provider configuration

- Saved the POC and rebased onto main at `5269972` (named Inference models and local
  settings support). The rebase applied cleanly; upstream provider selection and
  generation defaults remain intact alongside the editor tools and instructions.
- Updated the live-test startup guidance to the new named-connection setting.
- Validation: 26 frontend assistant tests, 13 Inference tests, and 6 assistant
  integration/hosting tests pass. Frontend and Playwright TypeScript checks pass.
  .NET checks used a separate artifacts directory to leave the running app untouched.
- Recovered the deleted provider-config worktree's effective local settings from
  three matching Aspire runtime snapshots. Reconstructed the AppHost local file in
  main and this checkout, including the OpenRouter credential and
  `z-ai/glm-5.3-flash` model selection; explicitly disabled per-worktree model hosting.
  Files remain Git-ignored with owner-only permissions. No separate original server
  local file was found; AppHost forwards these settings to the server.
- Added both project-local settings paths to VS Code's `git.worktreeIncludeFiles`
  in main and this checkout so future worktrees inherit whichever files exist.
- Restarted this checkout with the recovered OpenRouter configuration after a
  successful AppHost build. Backed up and restored the isolated database across
  the restart; the playground retains the user's added text. No new GPU model
  resource was created and the shared vLLM container was left running.
- Live OpenRouter validation: all three existing editing scenarios pass (heading
  at cursor, selected heading text, and replacing a word elsewhere). An additional
  browser check selects only `Recovery` in `Recovery procedure`, asks "Change this
  to Incident.", and verifies `Incident procedure` with the paragraph unchanged.
  This small sample demonstrates the recovered configuration and general tools
  working together; it does not establish a long-run model reliability rate.

## Position argument validation follow-up

- User reported repeated append failures despite earlier successful heading edits.
  Inspected the actual shared browser conversation through the integrated Playwright
  tools: the heading edit used numeric positions, but all five failed append calls
  contained `"from":"131"` and `"to":"131"`. Each tool result correctly reported
  expected number / received string; retries repeated the same invalid arguments.
- Retained strict integer arguments after user feedback: the schema declares integer
  positions and rejects numeric strings rather than coercing them. Regression tests
  cover the advertised schema and runtime validation.
- Document-end insertion is covered as a normal ProseMirror range operation. Tool
  guidance clarifies that it creates a new text block without a leading newline;
  literal newlines do not split existing blocks. Added a live append scenario.
- Validation: 35 focused frontend tests and frontend TypeScript pass. The
  deterministic browser edit/undo/publication regression and live OpenRouter
  paragraph append both pass with the restored integer-only schema.
- Retried the user's three-sentence append in that same shared browser conversation.
  Captured the incoming AG-UI response stream: its edit arguments were numeric
  `from: 131, to: 131`, and the tool returned `applied: true`. The new paragraph is
  visible in the playground. This confirms invalid argument types caused the earlier
  validation failures, not the document-end position. The original provider response
  was not captured, so model generation versus provider conversion is not established.

## Strict provider schemas and continuation repair

- Enabled the OpenAI adapter's `strict` tool option in the assistant's default
  `ChatOptions`. Integer-only validation remains in the editor tool.
- Found an additional concrete transport bug in AGUI.Server 1.0.0: after a client
  tool result, continuation proxies replace the original description and parameter
  schema with an empty, parameterless function contract. Enabling strict alone
  would enforce that empty contract. Restored client declarations on those proxies
  while retaining the SDK's approval and invocation behavior.
- Added an endpoint integration regression using the actual OpenAI adapter and a
  recording HTTP transport. It verifies serialized `strict: true`, closed object
  schemas, required properties, and preserved integer parameters and description
  on both the initial request and a tool-result continuation. All 7 assistant
  integration/hosting tests pass.
- Rebuilt only this worktree's server and exercised the current
  `z-ai/glm-5.3-flash` OpenRouter configuration through the integrated browser.
  In a scratch document, seven edit calls all returned `applied: true`: heading
  replacement, two paragraph appends, an elsewhere word replacement, a word edit
  from a partial-word selection, an exact selected-word replacement, and deletion
  of a whole paragraph. Appends produced distinct paragraph nodes; the last append
  preserved the existing heading and paragraph.
- Captured incoming AG-UI tool-argument deltas and outgoing tool results. All seven
  edits used integer `from` and `to` values; there were no validation or run errors.
  One additional prompt described an outdated selection; the assistant read the
  live context and correctly declined the already-satisfied replacement. That
  no-op is excluded from the seven edit calls.
- This is a small functional sample, not an A/B reliability benchmark. Strict mode
  and preserved continuation schemas changed together; strict enforcement also
  depends on the selected provider. The schema-loss bug is verified independently,
  but the original failed provider payload was not captured, so it cannot prove
  the sole cause of the earlier string arguments. Qwen was not retested in this run.
- Removed the scratch test page, restored normal browser fetch behavior, and
  returned the shared tabs to the original playground. The app remains running
  at port 45817; the shared vLLM instance was untouched.

## Review feedback: validation ownership

- Removed duplicate integer and nonnegative-position checks from tool execution;
  the assistant runtime validates the Zod schema before executing the tool. Range
  ordering and document-size checks remain next to the editor operation.
- Routed direct edit tests through schema parsing and reduced primitive-validation
  coverage to the observed numeric-string regression and advertised integer schema.
  Removed the unused dispatch assertion from the schema-only test.
- Validation: all 27 focused frontend assistant tests and TypeScript checking pass.
