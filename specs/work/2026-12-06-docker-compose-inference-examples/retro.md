# Retrospective

- The initial shared-base design optimized repository maintenance over the user's
  copy-and-customize workflow. Treat each exhibit as the reuse boundary: intentional
  duplication in four small standalone examples is preferable to cross-directory
  dependencies. Share general guidance, not required runtime configuration.
- The assistant's existing disabled mode was sufficient. Deriving the template's
  enable flag from a credential avoided a C# behavior change for example setup.
- All inference entries validate even when disabled, so the disabled OpenRouter
  entry must still have a nonblank placeholder key. Configuration rendering alone
  does not verify runtime startup or provider access.
- Independent review caught the missing `.env` ignore rule before completion.
- Use actual telemetry queries in documentation: startup success is not proof of
  ingestion. Logs, traces and metrics were verified separately.
- A version-pinned upstream readiness marker avoids maintaining duplicate readiness
  logic for LGTM's internal services.
- Future work, if requested: authenticated end-to-end example walkthrough and live
  OpenRouter tool-call validation. No broader provider or dashboard work was needed.
