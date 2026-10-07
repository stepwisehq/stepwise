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

The app is intentionally left running at <https://localhost:44771> at the user's
request. A small sample page is available at
<https://localhost:44771/1/9/01a11502-1f53-77c3-be39-336acf8b121d>.
Sign in with the Development persona, enter Edit mode, place the cursor or select
text, then open Assistant.

This worktree's server connects to the already-running shared model endpoint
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
- Copying local settings is pending: neither a filename search including ignored
  files nor a case-insensitive recursive search found `appsettings.Local.json` under
  the main worktree at `/home/greg/projects/stepwise`. Requested the source location.
- The existing app and shared model remain running; runtime reconfiguration awaits
  the requested local settings files.
