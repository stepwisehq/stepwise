# Retrospective

- A CSS upgrade can activate existing class names that previously had no effect. Check computed flex properties and validate the smallest causal fix first.
- The first implementation unnecessarily rewrote resizing around per-event deltas from the constrained width. This lost the mouse-to-divider relationship after dragging beyond a stop. Its tests incorrectly asserted immediate reversal, encoding the introduced bug rather than the intended interaction.
- Preserve absolute pointer tracking: while the mouse is outside the permitted range, the divider remains at the stop until the mouse returns to it.
- The rewrite was removed entirely. The final production changes are limited to flex growth and mutually exclusive active/inactive background classes. The regression story checks the intended pointer-position behavior and active highlight at both stops.
