# Hey API migration retrospective

## What worked

The side-by-side milestone caught transport and DTO differences before consumer edits. Inheriting one generated SDK class retained named flat methods without an endpoint-wrapper layer. A request-local XHR adapter beneath Fetch reused generated response parsing, Date transformations, fields envelopes, and centralized errors across all four raw uploads.

The captured server document changed only by removing the download operation. Comparing schemas and operation IDs with the old snapshot prevented unrelated API changes from slipping into the migration. Full-tree regeneration checks now work offline in frontend CI; deliberate changed, missing, and extra file probes verified that failures are detected.

Real Chromium checks were necessary for cookies, native progress, in-flight cancellation, browser-provided length, and exact downloaded bytes. Unit transport doubles established separate evidence for concurrent progress isolation, network failures, nullable/missing dates, and opaque JSON.

## Lessons

- Inspect the pinned generator's output. Version 0.99.0 uses synthesized route IDs for `nesting: 'id'`; operation IDs with a never-matching delimiter preserve the approved method names.
- Canonical JSON sorting can change which request media type appears first. Keep the real snapshot intact and prioritize the existing concrete JSON type in the generator-only projection.
- Default required-date transformations can produce the epoch or Invalid Date for null/missing fields. Use schema-directed generator hooks and test nested references, collections, and arbitrary JSON boundaries.
- Faster client response handling can expose UI lifecycle assumptions. Wait for the specific document's initialization in browser tests; do not use sleeps or mistake an older editor connection for the new one.
- Browser protocol inspection may omit XHR Blob request bodies. Downloading the persisted file gives stronger byte-level evidence than relying on request-inspector availability.

## Suggested follow-ups

1. Resolve [editor initialization](../../../ui/src/hub-client/HubClient.ts) ownership so users cannot lose input before initial synchronization. Re-enable the skipped [HubClient regression](../../../ui/src/hub-client/HubClient.spec.ts) and [document journey](../../../StepWise.Playwright/tests/pages.spec.ts) when product behavior is fixed.
2. Correct execution attachment acceptance in [ActiveStep](../../../ui/src/components/Workflow/step/ActiveStep.tsx) / [FileUploader](../../../ui/src/components/FileUploader/FileUploader.tsx), then add a UI drag/drop and cancel journey.
3. Add a browser fixture with two organization memberships to verify the visible selector and autorun wiring end to end.

These follow-ups are outside the approved API migration scope. The [work record](./README.md) contains final validation and limitations.
