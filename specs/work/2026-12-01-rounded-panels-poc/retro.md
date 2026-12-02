# Retrospective

- Review the entire feature diff against its original baseline. Earlier work is not
  automatically an accepted architectural decision.
- Ask reviewers to assess scope, ownership, reuse, and project conventions as well
  as runtime regressions. State what a clean review actually covered.
- Rounded surfaces do not require replacing TriGroup or redesigning toolbar sizing.
  Keep unrelated layout behavior unchanged unless a new, demonstrated regression
  makes an adjustment necessary.
- Use component-owned Tailwind utilities for ordinary layout and appearance. Custom
  CSS should have a concrete purpose, such as the targeted gutter-handle geometry;
  parent stylesheets should not own child toolbar internals.
- Keep shared visual choices in theme tokens. Let each component own how those
  tokens affect its surface and spacing.
- An outside resize handle needs an unclipped sizing wrapper and a separately
  clipped panel surface. Verify its hit target and actual drag behavior.

Deferred follow-ups: broader layout componentization, small-screen layout design,
and the existing saved-width timing issue. These are separate from this style work.
