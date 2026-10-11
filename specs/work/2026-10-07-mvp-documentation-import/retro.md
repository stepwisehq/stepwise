# Documentation import retrospective

Completed 2026-10-07.

## Lessons

- Reuse the transaction ownership convention at both provisioning and organization creation. `UseExistingOrNewTransaction` returns null when a caller owns the transaction; committing only an owned transaction lets registration roll back the organization, attribution identity, workspace, documents, publications, and indexes together.
- An existing workspace is enough to mark a one-time import complete. Check it before reading packaged files or creating the attribution user. This also preserves empty workspaces and custom names without adding an import-status subsystem.
- Persist attribution through the existing Identity store and identify it by a stable ID. Keeping it separate from development personas removes the environment dependency without adding memberships, privileges, or user-schema changes.
- Workspace navigation needs both state cleanup and a scoped view of cached data. The organization-wide page cache was reusable, but the page tree needed a local organization/workspace filter to avoid displaying documentation in Default.
- Async load guards and route handling must agree on ownership. Search starts loading before navigation; after rejecting a load from a departed workspace, the destination route must load its page on ordinary navigation too. Preserve an already-open page's mode instead of reloading it on every route update.
- First-organization lifecycle tests cannot share a database with fixtures that create authorization organizations. Reusing the existing PostgreSQL harness directly per test provided isolation without another infrastructure layer.
- A Production browser check caught integration gaps that store tests alone did not cover. Verify the visible page tree, cross-workspace search, direct URLs, and browser history alongside active store state.

## Follow-ups

No follow-up is required for the agreed MVP. If provisioning later supports synchronization or concurrent installation, revisit the workspace-existence marker and organization selection deliberately; do not extend this import loop implicitly.
