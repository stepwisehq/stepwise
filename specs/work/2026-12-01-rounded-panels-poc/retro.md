# Retrospective

- Rounded corners need surrounding gutters and a contrasting canvas to read as
  separate panels; radius changes alone are insufficient.
- Keep responsive spacing in one inherited token so overlays and content align.
- Use context-first names for component tokens consumed directly by CSS; reserve
  category-first namespaces for Tailwind utility integration.
- Removing a panel minimum width exposes toolbar constraints. Native wrapping
  keeps actions reachable without coordinating viewport calculations.
- A flexible center still needs a usable minimum when its siblings cannot shrink.
  Check the actual embedded-browser width; below the combined panel minimums, give
  the workspace horizontal scroll ownership rather than collapsing the center.
- Verify resize-handle placement before clipping a panel: this settings panel uses
  an inside handle, which remains usable with rounded overflow clipping.

Suggested follow-up: gather feedback on the 16px radius and density before extending
the treatment to other surfaces or revisiting the editor's minimum content width.
