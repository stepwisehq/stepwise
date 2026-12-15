# First-run administrator creation

Started: 2026-12-12
Status: Complete. Implementation, validation, and independent review finished.

## Agreed scope

A fresh self-hosted installation, including Docker Zoo, lets its first visitor create an administrator with email, password, and password confirmation, then signs them in without SMTP. Organizations are invisible during setup. Public registration stays disabled by default, and development persona login is preserved.

- Provision the `Default` organization (key `default`), default workspace, and documentation during first-run initialization, before HTTP requests are served. Reuse `OrganizationService` and its transaction-aware provisioning. The name is an initial display value and can be made editable later.
- Setup is required exactly when no organization memberships exist. The email-less documentation author has no membership and does not suppress setup. No completion flag or administrator-role query.
- The first visitor claims the installation; no setup token. Complete setup before public exposure. Docker Zoo binds to loopback by default.
- Create a normal Identity user with email as username, `IsSysAdmin`, primary organization membership, and `IsAccountApproved=true`, leaving `EmailConfirmed=false`. Identity confirmation accepts account approval or verified email; ordinary registration still requires email confirmation.
- Password recovery remains outside scope. The existing endpoint requires both verified email and configured mail, so SMTP alone does not enable recovery for the setup account. This limitation was discussed and accepted.
- The project is not deployed. No legacy database compatibility, backfills, or historical deletion recovery. Future user management must prohibit deleting/demoting the last administrator or removing their membership; no user-management operations are added here.

Exclude multi-organization management, invitations, new SSO configuration, tutorials, sample runbooks, rename UI, and broader user-management work.

## Implementation

### Startup and transactions

1. EF owns schema migration locking on its migration-history table.
2. First-run initialization runs independently of `AutoMigrate`, inside a transaction locking the existing system row before checking `IsInitialized`. Search seeding, organization/workspace/documentation creation, and the existing initialization flag commit together. Failure leaves initialization retryable.
3. Development provisioning reuses that organization rather than creating another one.
4. Setup locks the default organization row, then separately rechecks membership existence before creating the user and primary membership in the same transaction. A concurrent loser receives HTTP 409. Validation failure leaves setup retryable; the startup-created organization remains.
5. Cookie issuance occurs after commit. A lost response does not reopen setup; the created account can use normal login.

### Authentication and UI

- Auth discovery returns `isSetupRequired` and effective `isRegistrationAllowed`.
- Dedicated `POST /api/v1/auth/setup` validates request binding, origin, email, password, and confirmation. Shared registration validation is reused. The existing property-name resolver now supports model-level validation rules without member metadata.
- The React login entry shows setup, normal login, or development login as appropriate, including discovery loading/error/retry and submission/field/stale-setup states. Editing fields clears stale server validation errors so native validation permits retry.
- Client auth completion and safe return paths are reused. The API client was regenerated from live Swagger.
- Disabled registration is hidden and direct registration access is guarded. Configured public registration becomes available only after setup.
- New external-login links require locally verified email; setup approval is not proof of email ownership. Already-linked external identities are retrieved by provider key. No new SSO feature is introduced.

### Existing inference dependency

Documentation publication indexes pages. When semantic search is enabled, its configured embedding provider must be ready during startup. The no-inference exhibit is the service-free baseline; this change adds no auth service dependency. Decoupling indexing or recovering from a broken configured inference provider is outside scope.

## Validation

- Server build passed; ordinary EF migration adds only account approval (no setup state).
- UI TypeScript, production build, generated-client drift check, and 33 focused existing tests passed. Existing bundle-size/sourcemap warnings remain.
- Focused setup/documentation/registration integration suite: 10 passed after fixing the validation resolver.
- Non-inference hosted integration suite: 177 passed.
- Development browser smoke: persona login succeeded and navigated to `/`; disabled registration link absent.
- Final malformed-body regression checks: 3 setup tests passed, including empty/malformed/null/missing and explicit-null fields returning 400, preserving retryability.
- Real-inference hosted suite: 12 passed, including the updated registration fixture and startup documentation embedding.
- Embedded Server suite: 251 passed, 3 existing Docker/Kubernetes skips, no failures.
- Production-mode browser smoke on a fresh isolated database with auto-migrations enabled (matching Docker Zoo) and SMTP stopped before setup: fresh discovery and direct-registration gate, password mismatch followed by correction without reload, successful setup with both cookies, rendered default workspace, logout/password re-login, completed discovery, disabled registration, and selecting the seeded documentation workspace all passed.
- Final live Swagger recapture/regeneration, TypeScript, and generated-client drift check passed after the request-binding correction.
- Temporary Production launch-profile changes were restored byte-for-byte. Isolated Aspire was stopped after validation. The existing Docker Zoo instance was not modified.
- Whitespace checks pass outside the generated SDK separator noted below. No committed launch-settings changes or temporary test probes remain.

The generated SDK retains the generator's existing whitespace style; its new blank separator is reported by `git diff --check`, while generated-client drift verification passes.

## Independent reviews

Planning used independent GPT-6.1 Sol correctness and quality reviewers plus GPT-6.2 Astra (high) architecture review. Focused re-reviews covered scope simplification and startup/locking boundaries as the user refined the plan.

Three fresh independent read-only reviewers then reviewed the integrated implementation against HEAD plus untracked implementation files:

- Correctness (GPT-6.1 Sol): found stale server field errors could block corrected native form submission. Fixed by clearing errors on edit; focused source recheck passed.
- Quality/simplicity (GPT-6.1 Sol): no actionable findings. Existing services, local transaction ownership, and focused behavior tests were considered proportionate.
- Architecture (GPT-6.2 Astra high): found the same retry issue and missing request-binding guards. Both corrected, with focused source recheck passed. Explicit row locks were preferred over serializable retry handling or extra persisted state; the auth service keeps the transaction and shared eligibility cohesive.

These were source reviews followed by focused correction reviews, not a new whole-implementation review after every correction. Runtime results are recorded separately. No commits or PRs were created.

## Coordination and operational learning

GPT-6.1 Sol workers owned server implementation, UI/client, and hosted tests; the coordinator owned docs, browser validation, and review resolution. User authorized implementation after explicitly settling all product decisions and the three lock boundaries.

Interactive Aspire and hosted test AppHosts share a project discovery path. Overlapping them made CLI discovery select a test host, not the running app. Run hosted tests and interactive smoke checks sequentially. This was added to the existing agent startup instructions; no new normal startup procedure is required.

## Validation environment notes

Production smoke used the existing development AppHost with a temporary Production server launch profile and explicit `SW_Data__AutoMigrate=true`, matching Docker Zoo's schema setup. Production defaults do not auto-migrate an empty database; omitting that flag initially produced a missing-system-table startup error in the smoke harness, corrected without application changes. The embedded browser tool could not open the local dashboard, so browser checks used the repository's Playwright Chromium installation. A documentation-navigation probe initially used an incorrect accessible-name selector; inspecting the DOM and using the existing workspace control resolved the probe. No product change was needed.

## Naming follow-up

Renamed the approval property to `IsAccountApproved` and the new migration column to `is_account_approved`, updating the model snapshot/designer, setup/confirmation code, and tests consistently. No compatibility migration is needed for this unshipped change. All three setup integration tests passed after the rename. This naming-only follow-up occurred after the independent reviews above; no behavior or ownership changed. Recorded predicate-style boolean naming in AGENTS.md at the user's direction.

### Predicate naming pass

Applied the additional user-approved naming pass: discovery uses `IsSetupRequired`/`isSetupRequired` and `IsRegistrationAllowed`/`isRegistrationAllowed`; the controller local is `isSetupRequired`; new UI booleans use `isLoading`, `hasError`, `isSubmitting`, and `isSetupUnavailable`. Existing registration configuration, framework-owned names, and non-boolean error objects were preserved. Updated the corresponding OpenAPI schema names and regenerated the client without restarting the application. Build plus three setup integration tests, TypeScript, ten navigation tests, and generated-client drift verification passed. A focused independent correctness re-review found no missed references or behavior changes.
