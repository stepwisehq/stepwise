# Retrospective

## Scope and design

- Start from the actual product invariant. With no deployed installations and future protection of the last administrator, membership absence is sufficient; a durable setup flag and legacy backfills would add unnecessary complexity.
- Reuse first-run organization provisioning and the existing database lock conventions. Schema migration, startup provisioning, and browser setup have different transaction boundaries; none needs a separate locking subsystem.
- Preserve the distinction between account approval and verified email. That distinction also affects existing external-account linking and password recovery, not just the immediate login response.

## Implementation and validation lessons

- FluentValidation model-level `Include` rules have no member metadata. The existing property-name resolver needed null handling; exercising the real setup endpoint caught the failure.
- Server field errors passed into native React Aria validation must clear when inputs change. Otherwise correcting the value still cannot dispatch the next submit. Source review found this; browser correction/resubmission is part of final verification.
- This app disables automatic MVC invalid-model responses. New endpoints must check binding/model state before invoking validators; nearby development login already demonstrates the convention.
- Hosted test AppHosts and the interactive app share Aspire discovery identity in a worktree. Overlapping the runs made CLI discovery select a test host. Sequential tests and smoke validation avoid that collision; the existing README and AGENTS startup/testing guidance now record it.

## Deferred follow-ups

- When user management is introduced, preserve the last administrator and their organization membership across deletion/demotion/removal.
- Add verified-email and recovery UX when needed; configuring SMTP alone is insufficient for the initially unverified administrator.
- A future organization settings page may rename `Default` without changing its identity or this setup flow.
