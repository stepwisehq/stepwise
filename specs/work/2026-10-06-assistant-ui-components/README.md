# Assistant UI component integration

Status: complete.

## Scope

Use StepWise controls and semantic theme colors in the assistant POC. Keep assistant-ui responsible for the conversation runtime, composer, suggestions, streaming, cancellation, and tools.

## Phases

1. Inspect component and assistant-ui composition contracts — complete.
2. Integrate StepWise buttons, icons, shared input styling, and theme colors — complete.
3. Add a model-free Storybook preview and verify accessible interactions — complete.
4. Run frontend checks and review the diff — complete.

## Design

- Compose assistant-ui actions with StepWise buttons through `asChild`. A feature-local adapter maps native `disabled` to React Aria `isDisabled`; shared controls retain their existing prop contracts.
- Keep the assistant-ui composer input so its autosizing, keyboard submission, and IME behavior remain intact. Apply the same field style recipe used by StepWise inputs and text areas.
- Keep the thread view next to the transport integration and expose it for Storybook. The preview uses assistant-ui's local runtime with a deterministic streaming model and no server or authentication dependency.
- Use the app's semantic color tokens for light and dark themes; remove the panel's overrides of shared button styling.
- The composer container owns the text-entry focus ring, selected through `:has(textarea:focus-visible)`. The inner field has no separate ring; buttons retain their own keyboard focus treatment.
- The message viewport and long composer drafts use the existing `sw-scroller--slim` scrollbar style used by the app's side panels.

## Validation

- Frontend typecheck and production build pass. Vite reports its bundle-size and Tailwind sourcemap warnings.
- All three assistant tool tests pass; targeted ESLint and diff whitespace checks pass.
- Storybook's Controls interaction test passes in Chromium: initial focus, empty/whitespace disabling, suggestion submission, pointer cancellation, Shift+Enter multiline entry, keyboard button submission, keyboard cancellation, Enter submission from the composer, streamed Markdown, New chat, and Close.
- Verified the preview uses the semantic light/dark surface and text colors, with no horizontal overflow at the standard panel width.
- Focus refinement verified in Chromium: the inner text area has no ring or outline, its composer has the 2px focus ring, tabbing to Send retains the button's focus indicator, and forced-colors mode shows a visible 2px composer outline.
- Reviewed composition against the installed assistant-ui and React Aria implementations. Ref forwarding and event composition remain owned by the libraries; the feature adapter only translates disabled state.
- Initial validation used a local assistant-ui runtime. Subsequent full-app review passed the existing AG-UI workspace navigation/mode/history regression, and live Qwen responses correctly identified the current page and searched/read the assistant guide to return the requested three bullets.
- The editor browser's Storybook interaction test has intermittently stalled at Send enabling after simulated cancellation. The successful single preview run does not establish reliable repeated execution; the live app regression passes.

## Live review

- Started an isolated Aspire stack with the assistant enabled, semantic search disabled, and the already-running Qwen endpoint shared. The app is left running for user evaluation.
- Recovered startup by generating the ProseMirror bundle and rebuilding the stopped backend so the bundle was embedded in its assembly. Restarted only the backend; retained the database and UI.
- Reviewed screenshots at 1440 × 900 in light/dark themes, including the composer focus ring. Shared header/button colors match the panel after the normal color transition settles.
- The controls fit the app's visual language. The panel currently overlays the document and obscures its right edge; reserving space for the panel is the next layout improvement to consider.
- The answer was useful and followed the requested length, but supplied no source link. Page tool result cards/citations would improve verification.
