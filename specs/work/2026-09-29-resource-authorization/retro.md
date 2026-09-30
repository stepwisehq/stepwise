# Resource authorization implementation retrospective

## Lessons

- End-to-end authorization success coverage is necessary even for small handler corrections. Both file and workspace creation persisted successfully but returned errors because their generated resource links supplied the wrong route values.
- Test principals should carry organization claims independently of database memberships. This keeps the regression suite aligned with the agreed claim-freshness model and guards against accidentally adding operation-time membership queries.
- Shared authorization-test plumbing belongs in focused support files; the application factory should remain centered on host and database lifecycle.
- A small direct-WebSocket SignalR protocol helper gives end-to-end hub coverage through the test server without adding a production-style client dependency or crowding the application factory.
- Authorizing the persisted document once, before material lookup and group admission, removes the connection-time bypass while keeping the existing organization-claim handler as the authority.
- Authorization review should distinguish supported product flows from defenses against handcrafted clients. The current editor binds commit state to its document, and the agreed boundary is authorization of the requested action against the persisted target document.
- Explicit organization routes need two small checks: authorize the selected organization, then bind the loaded resource to it before protected response work begins. Resource authorization can then operate on the persisted entity without trusting the route ID as ownership proof.
- Ownership for related rows should come from the already authorized persisted parent. Deriving document attachment, file, and link organization from the validated document keeps the correction local and prevents route values from becoming ownership data.
- When an endpoint already authorizes an explicit organization route, adding that organization to the resource query is often the smallest complete fix. Deriving a new workflow revision's organization from the matched revision then avoids adding another authorization layer.
- Scoping a user-facing application-service lookup does not require tenant-filtering trusted background processing. Execution creation can bind its workflow to the supplied authorized organization while the runner continues checking out queued jobs across organizations.
- Header-selected resource endpoints need to constrain the primary entity before loading related rows. Loading run data only after an organization-scoped run is found keeps the entire read within the authorized selection.
- A shared service can support both user-facing and trusted internal execution mutations without ambient tenant state: accept an explicit organization for the HTTP operation while retaining a clearly separate unscoped wrapper for runner callbacks.
- Applying organization scope at the shared locked-load boundary covers response and review mutations before their domain rules run. The existing assigned-reviewer check remains an additional constraint after organization isolation, not a substitute for it.
- Re-read existing guards before changing a planned surface: execution attachment creation already validated its parent, while listing was the actual unbound path. Consolidating both on one persisted-parent lookup added malformed-row protection without duplicating authorization machinery.
- Successful attachment tests again caught a route-value typo after storage commit. Generated links need their declared route parameter names (`orgId` and `fileId`) covered end to end.
- Personal-list authorization must scope the whole relational query, not just its first table. Applying the selected organization to input steps, runbook executions, and runbooks protects against both ordinary cross-tenant results and inconsistent legacy relationships.
- Explicit route ownership must be checked before entity-level authorization when users may legitimately hold claims for multiple organizations. Otherwise a valid claim for the foreign entity can override the route's intended tenant boundary.
- Recursive relationship queries need the same organization/workspace predicate in both the anchor and recursive branches. Scoping only the requested child still allows a malformed foreign ancestor to cross the boundary.
- SignalR write authorization is only observable to the client when the client uses an acknowledged invocation. Routing that rejection through the editor also makes authorization failures actionable instead of leaving them as server-only diagnostics.
- React cleanup is safest when it follows the resource instances it owns. Depending directly on the editor and hub-client instances guarantees old document connections close when memoized identity changes.
- Existing-data checks should report relationship mismatches with enough identity and ownership context for deliberate repair, while avoiding automated ownership guesses.
- A successful SignalR handshake does not prove hub connection initialization completed. Terminal connection callbacks are needed for post-handshake authorization closure, and intentional disposal must suppress late errors from the old resource instance.

## Suggested follow-ups

- Reuse the shared A-only, B-only, both-organization, no-organization, and unauthenticated profiles when adding future organization-scoped entry points.
