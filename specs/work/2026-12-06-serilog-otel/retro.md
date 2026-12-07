# Retrospective

## Lessons

- Aspire ServiceDefaults already supplied Server metrics and tracing. Inspecting the existing composition avoided duplicating instrumentation or adding unnecessary packages.
- `UseOtlpExporter()` enables the logging pipeline implicitly. Replacing the application's logger requires an explicit decision about exporter ownership; Server now uses Serilog for logs and OTel signal-specific exporters for metrics/traces.
- The Serilog sink's configuration delegate handles Aspire's common OTLP variables, including authentication and resource identity, without custom parsing. Passing the composed `IConfiguration` preserves StepWise's `SW_` overrides.
- Moving to Serilog requires migrating `Logging:LogLevel` settings, including integration-test settings and user-local overrides. Document the migration beside development instructions.
- Keep the Serilog logger owned by each host's DI container and preserve the global static logger to avoid interference between independently hosted test servers.

## Follow-ups

No follow-up is required for this scope. Custom business metrics, database spans, and AI instrumentation should be added only when a concrete diagnostic need establishes which operations and attributes matter.
