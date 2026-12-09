# Document presence MVP

Status: complete.

## Scope and decisions

The user approved implementation of the proposed MVP on 2026-12-08. Defaults
carried forward: live Write-mode editors only, other participants' initials and
names, and a single-server in-memory roster. Read/Execute can show historical
versions and do not participate. Presence uses existing document Read access;
Write mode is not a new authorization permission.

- ProseMirror caret and range decorations with stable participant colors.
- Per-connection selections; avatar strip deduplicated by user, excluding self.
- Server-authenticated identities and document-scoped presence membership.
- Version-tagged selection messages only after local edits are acknowledged.
- Receiver maps through pending local edits and later transaction mappings;
  retains only the newest future selection per participant, drops stale updates.
- Blur/hidden clears selection immediately, independent of pending edits.
- Revisioned full membership snapshots; disconnect removes membership.
- Reconnect clears presence and rejoins only after document initialization.
- No persisted presence, server position history, cross-server roster, typing
  indicators, following users, or last-seen history.

Fresh cursor movement may lag during sustained unacknowledged typing. Existing
cursors map with document edits. Disconnect removal follows SignalR detection.
Single-server presence does not provide visibility across server instances even
though document commits already relay between instances.

## Phases

1. Server membership and selection transport.
2. Editor plugin, transport lifecycle, and avatar integration.
3. Focused tests and browser smoke checks.
4. Independent correctness, simplicity, and architecture review; resolve findings.

## Review and validation

The provisional plan received independent GPT-6.1 Sol correctness and simplicity
reviews, and GPT-6.2 Astra architecture review. Refinements include immediate null
selection delivery, transaction-based publication, explicit reconnect readiness,
revisioned membership snapshots, and mounted connection lifecycle.

Implementation validation:

- `dotnet test StepWise.Server.Tests/StepWise.Server.Tests.csproj -m:1 --filter FullyQualifiedName~DocHubAuthorizationTests`: 15 passed.
- `pnpm --dir StepWise.UI test:run`: 125 passed, one pre-existing skipped test for the separately scoped initialization overwrite race.
- `pnpm --dir StepWise.UI exec tsc -b --pretty false`: passed.
- Chromium: both existing editor tests passed (schema/publication persistence and concurrent editor convergence).
- Temporary two-user browser smoke passed: avatar membership, remote caret/range,
  blur clears while avatar remains, reload/rejoin restores a stationary peer,
  navigation removes membership, no save-error alert. Removed temporary test;
  durable coverage lives in plugin, hub-client, and server integration tests.
- `git diff --check`: passed.

Final independent reviews used fresh contexts: GPT-6.1 Sol correctness and
simplicity found no actionable issues; GPT-6.2 Astra architecture identified
presence backpressure and render-time listener ownership. Both were corrected:
transport retains one in-flight non-null update plus the latest replacement,
null clears bypass that gate, and presence registration happens in the mounting
effect. A focused architecture re-review accepted both corrections and the
presentation-only cursor-label adjustment. Tests were rerun after corrections;
this focused recheck was not a fresh whole-implementation review.

The first browser pass exposed caret names entering editor DOM text; labels now
use a safe data attribute and CSS-generated text with a separate accessible name.
A subsequent schema browser attempt encountered the known initialization race;
the final run passed. That pre-existing race is not resolved by this feature.

No database migration or dependency change was needed. The isolated Aspire app
was used with semantic search disabled for validation.

## Avatar ribbon follow-up

The user confirmed the cursor behavior with multiple browsers, then requested
slightly overlapping, bounded avatars inline with the formatting ribbon.

- Show five avatars plus a +N overflow badge; names remain available in tooltips
  and accessible image labels.
- Use a 4px overlap with opaque backgrounds and surface-colored separation.
- The ribbon owns the shared row; formatting controls shrink and scroll
  horizontally while avatars and the runbook action stay on the same line.
- Cursor behavior and live-Write-mode scope are unchanged.

Validation: TypeScript build passed; temporary Chromium smoke with 20 participants
passed at 1440px and 900px viewport widths, including bounded count and single-row
layout. The temporary probe was removed instead of adding permanent CSS tests.
Independent narrow correctness, simplicity, and architecture reviews completed.
The architecture review's accessible-name finding was fixed with image roles and
accepted on focused re-review. The final browser run includes the requested
4px overlap; the probe waits for enrollment before injecting sample participants.
The correctness suggestion to preserve read-mode presence was rejected because
read-mode participation is explicitly outside the existing MVP scope.

## Full review rerun after avatar changes

At the user's request, three fresh independent reviewers examined the entire
current implementation against `4a632889d2ab626d801c337f2ec93e257b2daef3`, including
untracked source/tests and the final avatar layout. The shared brief supplied
scope and validation without prior review conclusions.

- GPT-6.1 Sol correctness: no actionable findings.
- GPT-6.1 Sol quality/simplicity: no actionable findings; existing lifecycle,
  ordering, and backpressure state each serves a concrete purpose.
- GPT-6.2 Astra architecture (high): no blocking findings. A rejected initial
  JoinPresence on a still-healthy connection has no automatic retry or separate
  unavailable indicator; presence recovers on reload/reconnect. Classified as
  a non-blocking reliability limitation under the best-effort MVP scope, not a
  requirement to add timers or UI in this pass.

Coordinator verification: focused client tests rerun (12 passed, one existing
skipped initialization-race test); `git diff --check` passed. Server and browser
validation above was not repeated because implementation code did not change.
No implementation changes resulted from this rerun.

## Explicit lifecycle simplification

The user challenged the growth in independent HubClient fields and requested a
small explicit state machine rather than a collection of booleans.

- Presence is one discriminated union: `offline`, `awaitingRoster(sessionId)`, or
  `active(sessionId, roster, delivery)`. Delivery is `idle` or `sending(latest?)`.
- Automatic enrollment in the authorized Write connection setup removes the
  JoinPresence RPC, join readiness flags, pre-join event buffering, and its
  independent failure/retry lifecycle. The earlier standalone-join limitation
  is superseded by this protocol change.
- Server ordering is document Init, caller PresenceReady, caller roster, then
  peer roster notification. Claims supply participant identity without another
  user database lookup.
- SignalR owns transport state. Captured active-session object identity fences
  old asynchronous sends after reset; ordinary roster updates retain that
  identity. No generation counter is needed.
- A failed connection enrollment removes membership and notifies remaining
  peers, since SignalR does not invoke hub disconnect cleanup after a failed
  OnConnectedAsync.
- The unused client document-init wrapper was removed; only real connection
  initialization resets presence. Cursor/blur behavior and avatars are unchanged.

This removes five coordination concepts rather than hiding nine fields in an
object. The client now has one presence member alongside its original document
collaboration fields, with the valid lifecycle and delivery states explicit.

Validation: 125 UI tests passed (one existing skipped initialization-race test),
TypeScript build passed, and 15 server integration tests passed. Both existing
editor browser tests passed. A temporary two-user browser probe forcibly closed
the WebSocket and verified automatic reconnect, stationary cursor restoration,
blur clearing, and departure cleanup; it passed and was removed.

Fresh correctness and simplicity reviews accepted the explicit state model and
identified the failed-enrollment departure notification, which was corrected and
accepted on focused recheck. A fresh final GPT-6.2 Astra architecture review of
the integrated corrections found no blocking issues. An optional server-side
membership-check reduction was not needed for the requested client state-machine
change. No implementation changes followed that final architecture review.
