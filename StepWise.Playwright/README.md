# StepWise Playwright tests

This package is the local TypeScript end-to-end suite for StepWise. It is intentionally
attach-only: Playwright never starts, stops, or restarts the application. The suite uses
Chromium, one worker, fresh browser contexts, the real server and PostgreSQL database,
and the development personas provisioned by a Debug + Development server.

The package was bootstrapped with Playwright's official pnpm initializer:

```bash
pnpm create playwright StepWise.Playwright --lang TypeScript --browser chromium --no-examples --no-browsers --quiet
```

The generated Chromium configuration was then narrowed to the attach-only StepWise behavior
documented below. Browser installation remains an explicit machine setup step.

## Fresh checkout

Use Node 22.13+ on the Node 22 line, Node 24, or Node 26+. Install the repository
dependencies and matching Chromium browser:

```bash
pnpm install
pnpm --dir StepWise.Playwright exec playwright install chromium
```

On Linux, install Chromium's system libraries once per machine. This usually requires
administrator access:

```bash
pnpm --dir StepWise.Playwright exec playwright install-deps chromium
```

Restore .NET dependencies and start an isolated Aspire stack from the repository root:

```bash
dotnet restore StepWise.sln -m:1
aspire start --isolated --apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive
aspire wait server --apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive
aspire wait ui --apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive
aspire describe --format Json --apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive
```

Use the public `ui` URL from `aspire describe`; do not use the internal Vite process port
or assume a fixed port. Set it as an origin with no path, query, credentials, or fragment:

```bash
export STEPWISE_UI_ORIGIN=https://localhost:45001
pnpm test:e2e:typecheck
pnpm test:e2e
```

TLS verification remains enabled by default. Prefer trusting the ASP.NET Core development
certificate. If the browser on the test machine cannot trust an ephemeral local certificate,
opt in explicitly for that run:

```bash
export STEPWISE_IGNORE_HTTPS_ERRORS=true
```

Stop only the validation-owned stack when finished:

```bash
aspire stop --apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive
```

## Commands

Static checks run without an application stack or `STEPWISE_UI_ORIGIN`:

```bash
pnpm test:e2e:lint
pnpm test:e2e:typecheck
pnpm --dir StepWise.Playwright lint:fix
```

ESLint uses the recommended JavaScript, type-checked TypeScript, and Playwright rules.
The UI and this package share their style settings in [eslint.rules.mjs](../eslint.rules.mjs):
no semicolons, four-space indentation (with the same conditional/JSX exceptions), and
unused-variable warnings. Warnings do not fail the lint command.
TypeScript checks cover configuration, fixtures, API helpers, page objects, and tests;
Playwright rules apply to tests. Missing awaits fail linting, and
generated reports and test results are ignored.

Run these from the repository root after setting `STEPWISE_UI_ORIGIN`:

```bash
pnpm test:e2e
pnpm test:e2e:ui
pnpm test:e2e:debug
pnpm test:e2e:report
```

Forward Playwright arguments after `--`, for example:

```bash
pnpm test:e2e -- tests/pages.spec.ts
pnpm test:e2e -- --repeat-each=3
```

The terminal reporter is always enabled. The HTML report is written to
`StepWise.Playwright/playwright-report`, while failure screenshots and retained traces are
written to `StepWise.Playwright/test-results`. Both directories are ignored by Git.

## Fixtures and data ownership

Tests that request only Playwright's `page` fixture start unauthenticated. Authenticated tests
request a test-scoped session, which discovers and signs in a Developer persona by default;
tests may select Administrator through the fixture option. Cookies live in the test's browser
context and are never stored in the repository.

The rename journey creates a UUID-named workspace and runbook through the public APIs, then
uses the UI for the mutation under test. Fixture teardown deletes only that owned runbook,
including after a failed assertion. The workspace API has no delete operation, so an empty
test workspace remains until the validation-owned disposable database is stopped. The suite
does not modify persona profiles or organization settings.

The login-to-creation journeys in `tests/login-page-creation.spec.ts` start signed out and use
the development login UI, the landing page, and the Knowledge header button before creating
a document or runbook. They do not use authenticated fixtures, direct workspace navigation,
or reloads to prepare creation: those shortcuts can bypass workspace initialization bugs.
They create only their own page in the workspace reached through the UI, then enter unique
content, publish, reload, and verify persistence. A `finally` block deletes the created page.
Run these journeys against the isolated disposable stack because they exercise the normal
default-workspace flow. Keep the existing direct-navigation tests for focused feature coverage.

The publication journeys use the shared owned-workspace fixture and create document and runbook
pages through the UI. Both variants publish an empty page, edit and publish prose without steps,
and reload to check the released content and publication references. Each deletes its created
page in a `finally` block, including after a failed assertion. The runbook variant also checks
that Run is disabled and that a direct execution request returns HTTP 400.

Keep journey assertions in test files. Page objects should remain small and own only repeated
semantic locators and UI interactions. API helpers should cover setup, persistence checks, and
targeted cleanup rather than wrapping the generated application client.

## Schema form component verification

The separate schema-form configuration attaches to Storybook and exercises the real task settings component using the schema fixture checked against .NET export. It does not start the application or Storybook. Start Storybook separately, then run:

```bash
pnpm --dir StepWise.UI storybook --port 6016
pnpm --dir StepWise.Playwright exec playwright test --config schema-form.config.ts
```

Set `STEPWISE_STORYBOOK_ORIGIN` to attach to another Storybook origin. These tests cover headers, save/reset/reopen, defaults, expression values, required-field errors, and readonly controls without database setup. The main application configuration separately verifies API schema serialization, authentication errors, and page rename against the isolated Aspire stack.
