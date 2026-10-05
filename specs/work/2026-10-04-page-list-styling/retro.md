# Page list styling retrospective

Status: Implementation and review complete; validation passed with the native-pointer Escape limitation recorded in [README.md](./README.md). The initial application startup blocker was resolved on a fresh startup.

## Research lessons

- A component migration can duplicate hierarchy spacing when an inline utility calculation and a stylesheet both own indentation. Use RAC's public level variable with one component-owned rule.
- Initializing expansion when a shared store first becomes nonempty is not equivalent to initializing from the complete hierarchy. Default-open behavior with remembered collapses can be derived from current data without coordinating request timing.
- Hover and selection backgrounds on different nested elements do not share CSS precedence. Give the row a single owner for competing state visuals.
- Preserve user-facing behavior through the new component's supported APIs rather than restoring obsolete DOM structure.

## Implementation lessons

- Make the tree item the sole owner of competing state backgrounds. RAC's existing data attributes make precedence explicit without extra React state or DOM listeners.
- Reserve border space before selection. A transparent border on every row preserves title positions and drop geometry when selection changes.
- Use the wrapper's existing size API and nonshrinking placeholders/icons. Equal control columns align parent and leaf titles naturally, even in a narrow sidebar.
- A separate grip is not necessary when an existing page icon can serve as RAC's accessible `drag` button. Reusing that icon removes a visual column while retaining row pointer dragging and keyboard drag access; measure the marker, control, and text gaps as one sequence.
- Button-level text utilities can defeat selected-row text inheritance. Replacing them locally through the existing class merging API preserves selected icon contrast without redesigning the generic button.
- Verify foreground and background together for transient pressed states. Draggable RAC rows can stay unselected until pointer release, so selected-row contrast cannot cover a pale pressed background in dark mode.
- Derive expansion from the current domain hierarchy minus explicit collapses. This handles empty stores, deep-link-first arrivals, and leaves becoming branches without request timing coordination.
- Keep collapsed preferences in the existing context that outlives the sidebar, and clear them in its organization reaction. Skip leaf pages when adapting expansion events so a temporarily childless branch keeps its earlier preference.
- RAC 1.21.1 retains hidden descendant keys during expansion toggles. Verify that contract and test actual ancestor/descendant interactions instead of inferring collapses from visible rows.
- Use one consistent OrgCtx in story providers and WorkspaceCtx. The old fixture had two organization contexts, which could hide an organization-dependent regression.
- Give every fixture a fresh store. Explicit hierarchy-arrival and remount controls expose races reproducibly while keeping transport stubs around the real MobX behavior.
- Fresh fixture stores can multiply constructor-started background work. Suppress unrelated polling before construction through Storybook's setup hook and restore the mock through its cleanup contract; retain state isolation without changing application lifecycle code. Verify repeated story switches and outstanding timers, since assertion libraries also schedule temporary one-second timeouts.
- A successful Storybook build does not execute `play` assertions. Check browser execution and Storybook's completion status separately. RAC chevron names are composed by `aria-labelledby`; query the meaningful accessible prefix instead of changing library labeling to satisfy tests.
- Actual pointer and keyboard input, geometry measurements, and computed styles caught verification assumptions that a screenshot/build alone would miss. Wait for inherited button color transitions before checking contrast.
- Resource readiness can be transient: an Aspire resource initially reported healthy and then exited during development initialization. Inspect final resource state and startup logs before treating an application smoke test as available.
- Native browser drags and synthetic keyboard cancellation are separate verification paths. Record the input method and observed result; do not introduce interaction plumbing to compensate for an unconfirmed headless-browser result.

## Suggested follow-ups

- Generate the Prose bundle before a clean AppHost startup. The initial server rebuild did not clear its missing-source failure, while the next fresh AppHost startup succeeded. Investigate that build/startup ordering separately if it recurs; application deep-link and read/edit/read smoke testing now passes.
- Confirm native pointer Escape cancellation in interactive Chromium and compare against the baseline; headless synthetic Escape/CDP cancellation left subtree feedback visible, while keyboard Escape and dropping outside passed.
- Keep the focused interaction stories available for future Page list changes. A permanent CI story runner can be considered separately; no new framework or configuration was needed for this fix.
