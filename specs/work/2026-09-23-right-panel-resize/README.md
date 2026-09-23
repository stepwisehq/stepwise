# Right panel resize

Status: Complete

## Scope and findings

Restore smooth resizing of the runbook's right panel following the UI dependency upgrades.

Tailwind 4 recognizes `grow-1`, which previously did not generate a utility. The right panel consequently shared free space with the center panel, and the existing resize code fed that expanded width into subsequent updates. In a 1600px browser viewport, the original 400px panel grew to 768px and stayed there through successive drag movements.

## Final implementation

- Change `grow-1` to `grow-0` on the runbook right panel. Existing shrink behavior, minimum widths, pointer tracking, and persistence remain unchanged.
- Make the active blue and inactive transparent handle backgrounds mutually exclusive so the blue highlight persists while dragging beyond a stop, until release.
- The panel story now supplies a representative three-column layout and checks that the divider follows the mouse, remains constrained while the mouse is beyond either stop, and resumes following when the mouse returns. It also checks the active highlight at both stops.

## Validation and review

- Reproduced the original flex-growth regression before changing the class.
- Restored the original panel component after user feedback identified a behavior change introduced by an unnecessary rewrite.
- Checked the final class-only fix with real Chromium mouse input: normal tracking, overshoot at both stops, return while still outside the permitted range, and tracking after reentry. Width/position assertions allow the existing one-pixel border rounding.
- Browser pointer-event checks confirmed a blue background while off-hover at both stops and a transparent background after release.
- TypeScript checking and `git diff --check` passed.
- The app remains running through Aspire for user review at https://localhost:46457.
