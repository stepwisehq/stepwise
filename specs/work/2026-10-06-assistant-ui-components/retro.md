# Retrospective

- assistant-ui's `asChild` actions supply native `disabled`. React Aria buttons need `isDisabled` so DOM behavior and interaction/render state agree. Keep that translation local to the feature rather than changing the shared button contract.
- Sharing the input style recipe lets assistant-ui keep textarea autosizing, keyboard handling, and composition behavior. Replacing the primitive with a plain text area would also replace its autosizing implementation.
- A Storybook local runtime makes control composition testable without authentication, a database, or a model. Wait for observable enabled state after cancellation rather than assuming every runtime update commits synchronously.

## Suggested follow-ups

- Evaluate richer page/search tool rendering if that is the next desired product scope.
- Reserve layout space for the open assistant so it does not obscure the document.
- Resolve the intermittent Storybook simulated-cancellation interaction stall before relying on that preview test for automated validation.
