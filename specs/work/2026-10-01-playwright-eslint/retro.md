# Retrospective

- Type-aware linting catches missing awaits in helpers and page objects as well as tests;
  the Playwright recommended rules add test-specific checks.
- Playwright resumes fixture execution after `await use(...)` even when the test fails.
  Cleanup belongs in that lifecycle; the focused failure probe verified this behavior.
- Check transitive Node engine requirements when selecting lint tooling. Current
  typescript-eslint visitor keys require Node 22.13 even with ESLint 9.
- A future UI lint modernization can be scoped separately from this package's lint setup.
- Match existing repository lint conventions before choosing recommended presets. Shared
  rule settings keep formatting and severity consistent across old and new plugin names
  without requiring a UI tooling migration.
