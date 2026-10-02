# Playwright ESLint

Status: Complete.
Started: 2026-10-01.
Scope: Add local linting to the TypeScript Playwright package.

## Implementation

- Inspected the existing UI flat config: ESLint 8, typescript-eslint 6, formatting rules,
  and unused-variable warnings, without a package lint script.
- Added a package-local ESLint 10 config with recommended JavaScript, type-checked
  TypeScript, and test-scoped Playwright rules. Generated results and reports are ignored.
- Extracted the UI's three rule settings into a shared root module consumed by both
  configs: no semicolons, four-space indentation with conditional/JSX exceptions, and
  unused-variable warnings. Playwright uses ESLint Stylistic for the formatting rules,
  and its source files were auto-fixed to the shared indentation. Warnings remain non-fatal.
- Added package lint/fix commands, a root `test:e2e:lint` command, and usage documentation.
- Raised the root and Playwright Node 22 minimum from 22.12 to 22.13 for current ESLint
  dependencies. Node 24 and Node 26+ remain supported.
- Simplified runbook fixture teardown to Playwright's post-`use` lifecycle, removing the
  explicit throw inside `finally` flagged by the recommended rules.

## Validation and review

- Lint, lint auto-fix, and TypeScript checks passed.
- An in-memory lint probe confirmed missing promise awaits, missing Playwright assertion
  awaits, and focused tests produce diagnostics; generated output paths are ignored.
- A temporary Playwright probe used the real owned-runbook fixture with stubbed API calls:
  cleanup ran for both a passing test and an expected assertion failure (2 tests passed).
- Frozen offline dependency installation and `git diff --check` passed.
- Verified both configs use identical shared rule settings and diagnostics have the
  intended severities. Reviewed source auto-fixes for formatting-only changes.
- Reviewed the diff for scope: UI rule behavior and browser journey behavior are preserved.
  No full browser suite was run; validation required no application stack.

See [retro.md](./retro.md) for lessons.
