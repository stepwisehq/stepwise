# Development user provisioning and login

Status: implementation complete; local validation passed. Remote-origin validation was not available.
Started: 2026-09-13. Scope finalized: 2026-09-14.

## Outcome

Developers and browser agents can open a local or remote development instance,
select a predefined user, and enter the application with a normal Identity session.
A fresh development database gets the accounts and organization needed for this
flow automatically. Restarting the backend preserves their data.

## Agreed scope

- Enable provisioning and development login only for Debug builds running with
  `ASPNETCORE_ENVIRONMENT=Development`. Use the same backend-owned condition for
  provisioning, capability discovery, and login. No additional enable switch.
- Remote development is supported exactly like local development. Development is
  a runtime environment, not a localhost restriction. These instances are expected
  to be reachable only by intended developers; anyone with access to the enabled
  endpoint can use its predefined accounts.
- Provision accounts through application startup code using Identity and existing
  organization logic. Do not use EF `HasData`, `UseSeeding`, or migrations for
  development account records. EF remains the persistence layer.
- Coordinate application initialization through `ApplicationInitialization` in
  `server/src/Startup/`, with one awaited entry point in `Program.cs`. Each feature
  continues to own its initialization implementation.
- Provide three selectable users, backed by real database users and memberships.
- Relay the available users through the existing auth API/BFF surface and show a
  development user picker on the login screen.
- Establish ordinary cookies through Identity. Preserve normal authorization,
  password login, and logout.

## Initial development data

One organization with key `development`, display name `Development`, and a default
workspace. Use `OrganizationService.CreateOrg`, which already creates a default
workspace and its runbook container. Leave email-domain auto-enrollment unset.

| Persona key | Display label | Username/email | Access |
| --- | --- | --- | --- |
| `developer` | Developer | `developer@stepwise.test` | Ordinary member |
| `collaborator` | Collaborator | `collaborator@stepwise.test` | Ordinary member in the same organization |
| `admin` | Administrator | `admin@stepwise.test` | Same organization plus `IsSysAdmin` |

All three are confirmed accounts, created without passwords. Set their primary
organization and primary membership to the development organization. Their names
and access descriptions should be visible in the picker so selection is deliberate.

Keep one small, server-owned collection of persona definitions alongside the Auth
feature. Provisioning and login both use it. Give the personas fixed user GUIDs in
those definitions; resolve the organization by its stable key, not a hard-coded
integer ID. Only those defined user IDs are eligible for development login.

## Application initialization

Add `server/src/Startup/ApplicationInitialization.cs` with an extension method
`InitializeApplicationAsync(this WebApplication app)`. Replace the separate plugin
and database initialization calls in `Program.cs` with:

```csharp
await app.InitializeApplicationAsync();
```

Keep the initialization order explicit inside that method:

1. Await `InitializePluginsAsync()`.
2. Await `InitializeDatabaseAsync()`, retaining its existing `Data.AutoMigrate`
   behavior and database initialization.
3. Await development-user provisioning when Debug + Development is enabled.

These are ordinary sequential calls into feature-owned implementations. Do not add
initializer interfaces, automatic discovery, a pipeline framework, or background
startup tasks. Initialization must finish before the app accepts requests; a
failure prevents startup and propagates with useful context.

`Program.cs` still owns service registration, middleware, and endpoint composition.
The new class only coordinates initialization. This is not the older ASP.NET
`Startup` class pattern. Existing migration settings and behavior remain unchanged;
future initialization needs can be added explicitly to this entry point.

## Provisioning lifecycle

Call the awaited development provisioning hook after `InitializeDatabaseAsync()`
inside `ApplicationInitialization`. Keep the provisioning implementation and
service registration in the Auth feature.

Run it on every eligible startup:

1. Resolve or create the development organization and its default workspace.
2. Resolve or create each predefined Identity user through `UserManager`.
3. Ensure the required development-org memberships exist.

The hook creates missing records; it does not reset existing profiles, passwords,
permissions, or user-created content. Primary-org and admin values above are
initial creation values. Subsequent login uses the actual user's current claims.
An existing unrelated account with a conflicting username must not be silently
adopted or elevated; report the provisioning failure.

Use a scoped DbContext and a transaction for the provisioning operation. Surface
Identity creation failures as startup failures with useful context. Avoid a global
"first run completed" flag: newly added persona definitions must also be provisioned
on an existing database.

This hook is separate from `DatabaseInitializer.FirstRun` and its
`SWSystem.IsInitialized` flag. That existing path is conditional on `Data.AutoMigrate`;
provisioning should also work when the schema was migrated manually. It assumes the
schema is ready and does not introduce another migration mechanism.

## Backend contract

Extend `GET /api/v1/auth` with a `developmentUsers` collection, defaulting to empty.
Each entry has `id`, `displayName`, `userName`, and `isSysAdmin`. Resolve entries from
the shared persona definitions and their persisted users. This response is enough
for the UI to discover the feature; a separate build-info endpoint is unnecessary.
Password and Google capability discovery retain their existing behavior.

Add `POST /api/v1/auth/dev-login` with JSON body `{ "userId": "<guid>" }`:

- It is callable before authentication when the development feature is available.
- Check the common availability condition and the predefined user-ID allowlist.
- Resolve the persisted user and call `SignInManager.SignInAsync` with
  `isPersistent: false`, using the existing claims factory and cookie handlers.
- Return the existing `UserDto`, matching ordinary login.
- Return 404 when unavailable or when the requested user is not an available
  predefined account. Invalid request shapes use ordinary API validation.
- Accept no caller-supplied orgs, roles, claims, or arbitrary account impersonation.

Use a JSON POST rather than a login-by-GET URL. Apply same-origin protection to the
browser-facing operation, accounting for the existing proxy and forwarded headers.
Use one shared capability condition; do not reuse the existing diagnostic endpoint
switch, which enables diagnostics for Debug OR Development.

The result uses the existing `AUTH` and `AUTH_CLIENT` cookies. There is no new auth
scheme, JWT exchange, or automatic authentication of incoming requests.

## UI and agent behavior

The main UI is React/Vite; `/admin` is Blazor. Add the picker to the existing React
login screen using the auth-info response. Hide it when `developmentUsers` is empty.
Show the selected account and a clear sign-in action alongside ordinary login.

Extend the generated client contract through the repository's normal generation
workflow. In `AuthStore`, share successful-login handling between password and dev
login so the user, organization context, and login event stay consistent. On success,
follow the existing return-URL behavior. On failure, stay on the login screen and
show the error. Switching users initially means logout and select another user.

Interactive browser agents use the same visible picker. Programmatic browser
sessions can discover users and POST to the same endpoint through the browser's
request context before navigating. Use the UI/BFF origin so its cookies apply to
the page being tested, including remote development and forwarded ports. Do not
require manual JWT copying or browser cookie fabrication.

Document a short Playwright request-context example with the implementation.
Adding a Playwright Test installation, suite, persistent storage-state workflow,
or CI setup is outside this scope.

### Browser-agent login recipe

Use the UI origin reported by Aspire so the Identity cookies belong to the page
the agent will open. The browser context's request client shares its cookie jar
with pages created from that context.

```ts
import { chromium } from "playwright";

const uiOrigin = process.env.STEPWISE_UI_ORIGIN ?? "https://localhost:5001";
const browser = await chromium.launch();
const context = await browser.newContext({ ignoreHTTPSErrors: true });

const authResponse = await context.request.get(`${uiOrigin}/api/v1/auth`);
const { developmentUsers } = await authResponse.json();
const developer = developmentUsers.find((user: { displayName: string }) =>
    user.displayName === "Developer");

if (!developer) throw new Error("Development login is unavailable");

const loginResponse = await context.request.post(`${uiOrigin}/api/v1/auth/dev-login`, {
    data: { userId: developer.id },
    headers: { Origin: uiOrigin },
});

if (!loginResponse.ok()) throw new Error(`Development login failed: ${loginResponse.status()}`);

const page = await context.newPage();
await page.goto(uiOrigin);
```

## Implementation phases

1. Introduce `ApplicationInitialization` and consolidate existing initialization
   calls without changing their order or migration behavior. Add the shared
   availability condition, persona definitions, and awaited provisioning hook.
   Verify against a fresh and an existing development database.
2. Add auth-info discovery and dev login using ordinary Identity cookies. Cover
   gating, allowed users, and authentication behavior with focused backend tests.
3. Update the client and login UI; verify the complete local and remote browser
   flow and record the agent login recipe.

## Acceptance and validation

- `Program.cs` has one awaited application initialization call. Plugins initialize
  before the database, and development provisioning follows database readiness.
  Initialization failures prevent the app from accepting requests.
- Existing `Data.AutoMigrate` behavior is preserved. Development provisioning also
  works with auto-migrations disabled when the schema has been migrated manually.
- Debug + Development automatically provisions and exposes all three accounts.
- Other build/environment combinations expose no dev users, perform no dev
  provisioning, and reject dev login. Release behavior is a boundary check, not
  a separate CI/CD workstream.
- Repeated provisioning preserves IDs and existing content without duplicates;
  an existing database receives newly introduced persona definitions.
- Each selection issues the ordinary cookies, initializes the correct user and
  org in the UI, and survives a page reload.
- A regular member can use its organization but cannot access Admin; the initial
  admin persona can access Admin.
- Logout leaves the browser signed out. Selecting another user creates that
  user's session. Invalid or unrelated user IDs cannot sign in through this API.
- A browser agent can sign in through the picker or the API at the UI origin.
- Verify the workflow on local and remote development origins. If remote access
  is unavailable during implementation, record that validation gap explicitly.

## Deferred work

- `/auth/me`, replacing `AUTH_CLIENT`, and broader claims/session cleanup.
- Migrating Storybook from its existing JWT setup or removing bearer support.
- Additional organizations, authorization personas, or sample runbooks.
- Signing in as arbitrary existing personal accounts.
- A generic provisioning framework, reset-data commands, or shared-database
  multi-instance provisioning coordination.

## Review and current validation

Construction completed on 2026-09-14. `ApplicationInitialization` now coordinates
plugins, database readiness, and Auth-owned development provisioning through one
awaited call. The shared Auth definition owns availability, the fixed persona IDs,
provisioning, discovery, and the login allowlist. The Vite AppHost resource now uses
Aspire service discovery for its backend proxy instead of coordinating fixed ports.

Validation completed against a fresh Aspire-managed PostgreSQL database and again
against the existing database:

- The initial eligible startup migrated the schema, created one development
  organization and default workspace, and created three confirmed passwordless users
  with three primary memberships.
- Repeated startup retained exactly three users and memberships. Startup with
  `Data.AutoMigrate=false` skipped migration/first-run work and still ran development
  provisioning successfully against the ready schema.
- Auth discovery returned the three persisted personas. Development login returned
  400 for malformed bodies, 403 without a same-origin request, 404 for an unrelated
  user ID, and 200 for an allowed user.
- Successful login issued the existing `AUTH` and `AUTH_CLIENT` cookies. Those cookies
  authorized organization access and survived navigation; logout produced a subsequent
  401.
- Browser validation through the Aspire/Vite UI origin covered selecting users,
  Administrator access to `/admin`, logout, Developer login, and the expected 403 for
  Developer access to `/admin`.
- The generated TypeScript client and OpenAPI snapshot were refreshed from the live
  server. Focused UI linting passed, and the changed modules transformed successfully
  through Vite.
- The server test suite passed with 36 tests and 3 existing skips. Debug and Release
  server builds passed; the Release build compiles development availability to false.

The full UI build remains blocked by pre-existing errors outside this work: the
`TextField` input/textarea ref type, two `class` attributes in `Summary`, and the
missing Storybook `src/dev.json`. Remote development infrastructure was not available,
so the same-origin flow was validated through randomized forwarded Aspire ports but
not from a separate remote origin.

## Manual-test follow-up: runbook indexing

Manual testing exposed an existing rename/publish failure after the .NET 10 upgrade:
FlexLabs.Upsert generated `RunbookId` while PostgreSQL expected `runbook_id`.
The upgrade retained Upsert 7.0.0 and replaced global column-name configuration with
table-specific overrides. Both Upsert 7.0.0 and 10.1.0 read ordinary column names
without a store object identifier, so updating the package alone was insufficient.

The approved follow-up upgrades Upsert to 10.1.0 and sets default snake_case column
names after preserving the convention's table-specific mappings. No runbook service
rewrite or database migration is needed.

Validation on 2026-09-14:

- A regression test reproduced the default/table column-name mismatch before the
  fix and passed afterward for every runbook-search property.
- EF's `HasPendingModelChanges()` is false before and after the fix.
- The full server suite passed: 39 passed, 3 skipped. Debug and Release builds passed.
- An authenticated browser-origin API check against the existing PostgreSQL database
  created a temporary runbook, renamed it twice (search-index insert and conflict
  update), published it, and found its updated name in search. All operations succeeded;
  server telemetry confirmed snake_case upsert SQL.
- The temporary runbook was deleted through the API and a subsequent GET returned 404.
  The user's runbook was not modified. The app was left running for manual retesting.
