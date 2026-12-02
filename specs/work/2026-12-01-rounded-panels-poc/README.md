# Rounded panels POC

Status: Complete

## Scope

Apply the approved desktop styling: a flat left sidebar, framed editor/settings/
assistant surfaces, 6px panel corners, 3px gutters, and a rounded resize indicator
in the gutter between the editor and settings panel.

The full change is reviewed against `99176d7`, before the original POC, including
both inherited commits and this session's corrections.

## Implementation

- Shared theme tokens define panel radius, border, shadow, gutter, and light/dark
  canvas colors. The light panel surface uses neutral-50 for contrast.
- Existing components own their Tailwind layout and visual utilities. No new shell
  stylesheet or layout abstraction is introduced. The left sidebar offsets its own
  gutter margin so it remains flush without ancestor selectors.
- ContextBar retains its original fixed height, TriGroup composition, tab layout,
  title behavior, and spacing. Its caller explicitly selects standalone framing.
  A local Tailwind Variants definition owns its standalone and editing styles,
  following the existing component convention. TriGroup itself is unchanged.
- The settings panel retains its sizing wrapper and resize logic. Its rounded
  surface is a clipped inner element; the handle extends into the gutter outside
  that surface. The only custom page CSS is the five-line gutter-handle rule.
- The assistant's existing stylesheet owns its inset frame and clipping.

## Scope correction and reviews

The initial POC expanded into toolbar wrapping, title truncation, different sidebar
and editor minimum widths, horizontal workspace scrolling, and extra header
padding. Earlier reviews focused on runtime regressions and missed these ownership
and scope problems.

Two GPT-6.1 Sol agents audited the complete source diff against the pre-POC baseline.
The responsive and toolbar redesigns were removed, along with CSS that merely
replaced ordinary layout utilities. The original 600px editor minimum, sidebar
breakpoints, viewport dimensions, shell branches/keys, and scroll behavior remain.
A final independent source audit found no remaining actionable scope or architecture
issues. Browser verification was performed by the coordinating agent.

## Validation

- TypeScript and production build passed. Existing bundle-size and Tailwind
  source-map warnings remain. `git diff --check` passed.
- At the 1279px browser viewport, the sidebar starts at x=0, frames have 6px corners,
  the gutter and hit-testable handle are 3px wide, and the workspace has no added
  scrolling container.
- Runbook and document read/write modes retain 48px toolbars with visible actions.
  Standalone write toolbars have the requested frame; document writing without a
  sidebar retains the 3px left inset.
- A long document scrolls to its end inside the editor frame without scrolling the
  app window. An actual 60px handle drag changes the right panel width by 60px.
  The saved width was restored after the check.
- Assistant computed styles confirm 3px insets, 6px corners, and clipped content.
- The Tailwind Variants follow-up passed the build and independent GPT-6.1 Sol
  review. All four variant combinations retain the intended classes; browser
  checks confirmed read/edit colors, borders, radius, shadow, and height match
  the previous styling.

## Boundaries

This is a desktop visual change. Existing small-viewport limitations are preserved;
there is no mobile redesign, new responsive wrapping, or change to resize persistence,
authentication, backend, workflow behavior, or editor functionality. Broad layout
componentization remains deferred. The isolated development app remains running.
