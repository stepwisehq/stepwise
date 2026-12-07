# Server Serilog and OpenTelemetry

Started: 2026-12-06
Status: Complete.

## Scope

Wire Server logging through Serilog with its OpenTelemetry sink and retain console output. Enable and verify Server request, outgoing HTTP, and runtime telemetry through Aspire ServiceDefaults. Use Aspire-provided OTLP endpoints, authentication, and resource identity during development, with configuration-driven export elsewhere. Preserve structured ILogger events and correlate logs with traces without duplicate log export.

Keep the existing architecture and .NET 11 target. This work does not introduce a telemetry backend, custom business metrics, per-feature tracing, or change Runner logging.

## Plan

1. Inspect current wiring and verify supported Serilog sink APIs and package versions.
2. Implement Server logging and any necessary ServiceDefaults adjustments; add focused tests for application-owned configuration boundaries.
3. Build/test and validate an isolated Aspire run, including actual telemetry delivery.
4. Complete independent correctness and scope/simplicity reviews, resolve accepted findings, and record validation and lessons.

## Findings

Server already calls `AddServiceDefaults()`, which enables ASP.NET Core, HttpClient, and runtime metrics plus ASP.NET Core and HttpClient traces. OTLP export is conditional on a configured endpoint. Existing Server Serilog references are old and unused in startup. Aspire already supplies OTLP configuration to its Server project resource.

## Validation and review

- Restore and Debug build passed with existing unrelated compiler warnings.
- Embedded Server suite: 247 passed, 3 existing skips. The two new tests protect category-level configuration and Serilog-only logging registration/static logger ownership.
- Hosted integration selection (`AssistantHostingTests`, OpenAPI, documentation): 15 passed.
- `pnpm install --frozen-lockfile`: passed without lockfile changes; used for dashboard browser validation.
- Isolated Aspire run: Server healthy, structured logs delivered with Aspire's service/resource identity and authenticated gRPC OTLP configuration. Semantic search and local model disabled for this telemetry check.
- Sent a successful request to `/swagger/1/swagger.json` with a known trace parent. Aspire returned five correlated logs sharing the request span, exactly one request-start and one request-finished event, and one matching Server span.
- Aspire dashboard metrics: 38 instruments visible. Confirmed populated HTTP server and client duration metrics, GC allocation, and process working-set values through Playwright.
- `git -c core.whitespace=cr-at-eol diff --check`: passed (the shared defaults file retains its existing CRLF line endings).
- Stopped the isolated AppHost started for this task. The UI exited before dependencies were installed; Server telemetry was validated directly, and UI behavior was outside this change.

Two fresh, read-only GPT-6.1 Sol reviewers independently checked correctness and scope/simplicity. Both reported no actionable findings. No review-driven code corrections were required.

The embedded browser tool was unavailable, so dashboard validation used the repository's Playwright installation. These runtime probes were kept outside the permanent suite.

## Implementation

- Upgrade Server to centrally versioned Serilog.AspNetCore 11.0.1 and Serilog.Sinks.OpenTelemetry 4.3.0; remove obsolete direct core/console pins.
- Register DI-owned Serilog with console output, configuration-driven levels, scope enrichment, and conditional OTLP export. Preserve the static logger so independently hosted test servers do not interfere.
- Use the sink's configuration delegate for common OTLP endpoint, protocol, headers, service name, and resource attributes. Suppress instrumentation around exporter traffic.
- Opt Server out of the shared OTel logging pipeline and use signal-specific metric/trace exporters; retain the existing shared default for other consumers.
- Load local, prefixed environment, and command-line settings before telemetry registration. Migrate Server and integration-test log-level settings to Serilog.
- Document operational configuration in the repository README.

## Source evidence

- [Serilog sink configuration delegate](https://github.com/serilog/serilog-sinks-opentelemetry/blob/cdb9ec501ba0410c4220f40a4526ea10019f2f39/src/Serilog.Sinks.OpenTelemetry/OpenTelemetryLoggerConfigurationExtensions.cs)
- [Native OTEL variable handling](https://github.com/serilog/serilog-sinks-opentelemetry/blob/cdb9ec501ba0410c4220f40a4526ea10019f2f39/src/Serilog.Sinks.OpenTelemetry/Sinks/OpenTelemetry/Configuration/OpenTelemetryEnvironment.cs)
- [OTel combined exporter registration](https://github.com/open-telemetry/opentelemetry-dotnet/blob/d622e6c7c899527638b53a6b06919859f5752add/src/OpenTelemetry.Exporter.OpenTelemetryProtocol/Builder/OpenTelemetryBuilderOtlpExporterExtensions.cs)

Package/API evidence was checked with dotnet-inspect and its SourceLink-backed source inspection.

## Final test scope

Following user review, removed the telemetry-specific integration test and both telemetry startup tests. Test counts above record validation performed during implementation; these checks are not retained as permanent regression tests. Existing document persistence, save/reload, authorization, and SignalR behavior tests remain unchanged (17 relevant integration tests passed in the final 18-test run). Aspire smoke validation provides evidence for telemetry delivery. This cleanup changes no production behavior; no additional build or app restart was needed.

## PostgreSQL tracing follow-up

Enabled the existing `Npgsql` activity source in Server telemetry so database commands, including those issued through EF Core, can appear under document phase spans. Verified against Npgsql.OpenTelemetry 11.0.0's source that its `AddNpgsql()` extension simply subscribes to this source; no extra package is needed.

Aspire rebuilt and restarted only the server successfully, and the server reported healthy. The dashboard telemetry API returned new PostgreSQL client spans with database/query attributes after the restart. This smoke check confirmed export using background database activity; document nesting will appear on subsequent edits. Two independent read-only correctness and simplicity reviews found no issues. No permanent tests were added.
