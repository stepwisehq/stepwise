# Upgrade retrospective

- A version-only bump split direct and TipTap ProseMirror dependencies; resolve module identity before interpreting the resulting compiler errors as API removals.
- The existing unit suite passed even when the editor build failed. Keep real editor/browser and server collaboration checks in the implementation scope.
- Compare the generated schema with the server contract. TypeScript success cannot detect attribute loss through an outdated server schema.
- Establish historical-data requirements before proposing compatibility work. StepWise has no production deployment and needs no old-document compatibility, so adopting the current schema is preferable to adding overrides.
- Added a lightweight parity check and generation command using the actual shared editor extension composition, including conditional runbook nodes. This avoids a duplicate schema definition or separate schema-management subsystem.
- The investigation used two GPT-6.1 Sol researchers and a separate GPT-6.1 Sol reviewer. The reviewer requested a durable probe and precise browser-test scope; both were incorporated.

- Implementation used separate GPT-6.1 Sol workers for UI/schema and server exports, plus independent review. Actual managed schema tests and real-server browser checks confirmed the contract beyond JavaScript schema comparisons.
- Chromium offline emulation leaves existing WebSockets open or delays closure. The investigation verified reconnect by closing the native document transport, preventing reconnect attempts, asserting the peer remained stale, and then allowing actual SignalR reconnection. That temporary transport simulation was removed from the permanent tests during scope review.
- Rapid table edits can share a normal ProseMirror history event. Validate undo changes the document and redo restores exact JSON instead of assuming one command per undo event.
- Follow-ups: address the existing document-only initialization race and legacy workflowStep root-content restriction independently. Neither warrants expanding the dependency-upgrade patch.

- Separate investigation evidence from permanent regression tests. Dependency-resolution probes, same-schema serialization roundtrips, and bespoke transport fault injection helped establish upgrade safety but did not all justify long-term test maintenance.
- Review fixtures for alternate causes of success: a column-width attribute masked whether inconsistent alignment itself triggered HTML fallback. Removing that attribute made the retained test meaningful.
