# StepWise

## Architecture

- [Server feature conventions](specs/server-feature-conventions.md)

- [Workflow engine](StepWise.Server/src/Orchestration/README.md)
- [Workflow engine architectural review](specs/workflow-engine-architecture-review.md)

## Project folders

Top-level project folders use `StepWise.<Name>`, matching their .NET project names
where present. The application projects are `StepWise.Server`, `StepWise.Core`,
`StepWise.Runner`, `StepWise.Server.Tests`, and `StepWise.UI`,
alongside `StepWise.AppHost`, `StepWise.ServiceDefaults`, and `StepWise.Playwright`.
JavaScript package names remain independent of folder names. Feature folders and
framework directories inside projects retain their existing names.

[StepWise.Prose](StepWise.Prose/README.md) is retained as a reference and a starting
point for future V8 services. It is excluded from the solution, pnpm workspace,
server dependencies, and CI; ordinary setup and builds do not need its bundle.

## Setup

### Pre-requisites

* NodeJS 24 LTS (also supported: NodeJS 22.19+) installed via [nvm](https://github.com/nvm-sh/nvm)
* [pnpm](https://pnpm.io/installation): Run `npm install -g pnpm@8.15.4` after
installing NodeJS
* [.NET 11](https://dotnet.microsoft.com/en-us/download)
* [Aspire CLI](https://aspire.dev/get-started/install-cli/)
* [Entity Framework Core Tools](https://learn.microsoft.com/en-us/ef/core/cli/dotnet)
* Docker

### Setup steps

From `./`:
* Run `aspire certs trust` once per development machine.
* Run `pnpm run setup` to install workspace JavaScript dependencies from the lockfile.
* Run `dotnet restore StepWise.sln -m:1`.

VS Code runs the **Install dependencies** task when it creates an isolated worktree.
The task calls `pnpm run setup` from the new worktree's root and is also available
in the Agents window's Run menu. For other editors or worktrees created from the
command line, run the same command manually. Let setup finish before starting Aspire.
The task must be present in the checkout used to create new sessions.

Aspire and ASP.NET Core use the .NET HTTPS development certificate from your user
certificate store. Aspire supplies Vite's HTTPS configuration and exports its certificate
to a temporary directory outside the checkout. Linked worktrees share the user
certificate; no certificate files or mkcert setup are needed in the repository.
Use `localhost` URLs from the dashboard; this certificate does not cover `stepwise.local`.

On Linux, OpenSSL also needs the .NET trust directory in `SSL_CERT_DIR`. Add this to
your shell profile, then open a new terminal:

```bash
export SSL_CERT_DIR="${SSL_CERT_DIR:-/usr/lib/ssl/certs}:$HOME/.aspnet/dev-certs/trust"
```

Check trust with `dotnet dev-certs https --check --trust`. When browsing through
SSH or WSL from another machine, the browser's machine must also trust the serving
machine's development certificate. Trust only the public certificate there; keep its
private key on the development machine.

The server applies migrations and provisions a default organization, workspace, and
documentation before accepting requests. Development runs also provision the existing
development personas in that organization.

For a fresh non-development installation, open StepWise and create the initial
administrator using an email address and password. Setup signs you in immediately
and requires no SMTP configuration. The first visitor claims the installation;
complete setup before exposing it publicly. Public registration is disabled by default.
The initial account is approved for sign-in without marking its email verified.
Email password recovery still requires a verified address and configured mail.
See the [Docker Zoo examples](docker-zoo/README.md) for runnable demos.

### Run the distributed app

The main checkout keeps PostgreSQL on port 5432, the server on 5000, the Vite UI on
5001, and its existing PostgreSQL data:

```bash
aspire start --apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive
```

Use isolated mode in linked worktrees. Aspire assigns non-conflicting ports and the
PostgreSQL database is disposable; a full stop and start creates a fresh database:

```bash
aspire start --isolated --apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive
```

If you enable the assistant in multiple worktrees, use the
[shared model setup](#assistant-development) below to avoid starting a GPU model per worktree.

Inspect the allocated endpoints and wait for readiness before using them:

```bash
aspire wait feature-embeddings --apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive
aspire wait server --apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive
aspire wait ui --apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive
aspire describe --format Json --include-hidden --apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive
```

Semantic search is **off in the base app settings** and **on in Development** via
`appsettings.Development.json`, independently of Debug/Release builds. Set `Search:SemanticEnabled` or
`SW_Search__SemanticEnabled=true|false` to override it. This is a startup setting;
restart after changing it. AppHost reads the same setting and forwards the effective
value to the server. To start Aspire without TEI or model downloads:

```bash
SW_Search__SemanticEnabled=false aspire start --isolated --apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive
```

Skip `aspire wait feature-embeddings` in that mode. Publishing and title/content
keyword search still work, with no inference connection or model services required.
PostgreSQL with pgvector remains required for the schema in both modes. Publication
while disabled deletes the document's old vectors inside the publication transaction;
metadata-only updates preserve vectors and synchronize ownership. Re-enabling reuses
unchanged vectors; republish documents changed while disabled to generate new vectors.
There is no automatic backfill.

When enabled, Aspire runs the CPU build of Hugging Face Text Embeddings Inference
(TEI) for semantic search, using the native image for the host's architecture (amd64 or
arm64), and downloads the pinned `nomic-ai/nomic-embed-text-v1.5` revision
into the `stepwise-tei-models` Docker volume on first startup. Model loading can take
several minutes the first time; the server waits for TEI's `/health` endpoint. Aspire
supplies the dynamically allocated OpenAI-compatible API base URL to the server as
`ConnectionStrings__feature-embeddings`. To upgrade TEI or the model revision, change
`Tei:Version` or `Tei:ModelRevision` in `StepWise.AppHost/appsettings.json`.

For a server started without Aspire, supply these environment entries (use `env`
or your deployment environment for the connection name containing a hyphen):

```text
SW_Search__SemanticEnabled=true
ConnectionStrings__feature-embeddings=Endpoint=http://localhost:8080/v1;Model=nomic-ai/nomic-embed-text-v1.5
```

Explicit enablement is required outside Development; the endpoint must serve the supported model.
In the Development environment, the connection can also be stored with `dotnet user-secrets`.

The connection supports an optional `;ApiKey=...`. Only the supported Nomic model
and finite 768-dimensional embeddings are accepted. See the
[Docker Zoo examples](docker-zoo/README.md) for runnable Compose exhibits: keyword-only,
local semantic search, local GPU inference, and OpenRouter chat. Each includes Grafana
LGTM for logs, traces, and metrics, plus model cache/readiness and data migration guidance.
Each named example is a self-contained folder you can copy and customize. Compose pulls
`stepwisehq/stepwise:latest` by default; no local build, shared Compose base, or overlays
are required. The published application image currently targets Linux/amd64.

Resource restarts retain the running database. Stop only the AppHost selected by its
project path when finished:

```bash
aspire resource server restart --apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive
aspire resource ui restart --apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive
aspire stop --apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive
```

Aspire supplies the UI's HTTPS configuration. Running `pnpm --dir StepWise.UI dev` directly
uses HTTP; use Aspire for the full HTTPS development environment.

### Server telemetry

The server sends structured logs through Serilog's OpenTelemetry sink and keeps
console output. Aspire supplies the OTLP endpoint, protocol, authentication headers,
and service identity automatically. The dashboard's `server` resource shows logs,
ASP.NET Core, outgoing HTTP, and PostgreSQL command traces, and ASP.NET Core, HTTP client, and runtime
metrics. Logs written during a traced operation carry its trace and span IDs.
Health-check requests are excluded from tracing.

Server log levels use `Serilog:MinimumLevel` and its `Override` section in the
server app settings. For example, set
`SW_Serilog__MinimumLevel__Override__Microsoft.AspNetCore=Information` to enable
framework request logs. Existing local `Logging:LogLevel` overrides must be moved
to the corresponding Serilog settings.

Outside Aspire, console logging and instrumentation remain available. Set
`OTEL_EXPORTER_OTLP_ENDPOINT` to enable export to your collector; configure
`OTEL_EXPORTER_OTLP_PROTOCOL` (`grpc` or `http/protobuf`),
`OTEL_EXPORTER_OTLP_HEADERS`, `OTEL_SERVICE_NAME`, and `OTEL_RESOURCE_ATTRIBUTES`
as needed. Use the common OTLP variables for all three signals; the Serilog sink
does not read signal-specific `OTEL_EXPORTER_OTLP_LOGS_*` variables. Keep collector
credentials in environment variables or local secrets.

Document edit batches emit `stepwise.document.commit.duration` (seconds) from the
`StepWise.Documents` meter. In Aspire, select **server → Metrics → StepWise.Documents**
and choose that histogram to inspect latency percentiles. Filter `document.commit.outcome=saved`
for successful save latency; `duplicate`, `rejected`, and `error` separate retries
and unsuccessful attempts. The measurement includes transaction acquisition,
database lock waits, edit application, and persistence. It excludes browser/network
time, hub authorization, and broadcasting the result. A `document.commit` trace
span covers the same operation for investigating individual slow saves. Its child
spans, `document.commit.load`, `document.commit.apply`, and `document.commit.persist`,
show where time is spent. Duplicate submissions stop after loading; rejected edits
stop after application and validation. Transaction acquisition and disposal remain
included in the parent span and histogram.
Npgsql database-command spans appear beneath the phase that executes them, including
commands issued through EF Core.

### Assistant development

The assistant is optional and disabled by default. It uses Microsoft Agent Framework,
AG-UI, and assistant-ui, with vLLM serving Qwen3.5-4B. Open **Assistant** in the bottom
utility bar to search/read pages and navigate the app.

For development across worktrees, share one model instance to avoid allocating GPU
memory for each checkout. Hosting it requires an NVIDIA GPU; see the
[GPU setup instructions](StepWise.Server/src/Assistant/README.md#local-development) first.
Worktrees connecting to an existing model need no GPU setup of their own.

Start the model from your primary checkout without `--isolated`, enabling local hosting:

```bash
SW_Assistant__Enabled=true SW_LocalModel__Enabled=true aspire start --apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive
aspire wait assistant-model --apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive
```

This checkout owns a persistent model container at `http://localhost:8000/v1`.
Its endpoint is unproxied, so the model remains reachable after that AppHost stops.
Use one owning checkout; restarting it reuses the container unless its configuration
changes. The model continues occupying GPU memory until you explicitly stop it
with the following command while the owning AppHost is running (or stop its
container after the AppHost exits):

```bash
aspire resource assistant-model stop --apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive
```

In each isolated worktree, point to that model:

```bash
SW_Assistant__Enabled=true SW_Inference__Connections__local__Endpoint=http://localhost:8000/v1 \
  aspire start --isolated --apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive
aspire wait server --apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive
```

`LocalModel:Enabled` defaults to false, so consumer AppHosts skip the model container
and pass the configured connection endpoint to the backend. Databases, application
servers, conversation state, and tool execution remain separate; inference capacity is shared. Start the model owner
first. Consumer AppHosts do not start, stop, or wait for the external model.

An isolated run with `SW_LocalModel__Enabled=true` starts its own temporary model
container on an allocated port and stops it with the AppHost. The shared volume
caches model files only; sharing an endpoint avoids loading another copy into GPU memory.

See the [Inference guide](StepWise.Server/src/Inference/README.md) for named models, provider
connections, and an OpenRouter `appsettings.Local.json` example. See the
[assistant guide](StepWise.Server/src/Assistant/README.md) for the MVP's boundaries.

### TypeScript API generation

The UI uses the pinned Hey API generator, installed by `pnpm install`, with generated DTOs and a per-instance Fetch/XHR client. Capture the real OpenAPI document from the server origin reported by Aspire, then generate and verify locally:

```bash
pnpm --dir StepWise.UI api:capture <server-origin>
pnpm --dir StepWise.UI api:generate
pnpm --dir StepWise.UI api:check
```

Only capture needs a running server. Generation and frontend CI compare against the checked-in snapshot. See [UI API client guidance](StepWise.UI/README.md#api-client) for flat call signatures, Date/error behavior, uploads, and development certificate configuration.

### MCP

Enable the read-only `search_pages` tool and connect Codex using the
[MCP setup guide](StepWise.Server/src/Mcp/README.md). All MCP callers use one configured
existing user and organization without MCP authentication.

MCP Inspector is an optional Aspire resource. After enabling MCP and running
`pnpm install` at the repository root, start it from the dashboard or CLI:

```bash
aspire resource mcp-inspector start --apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive
aspire wait mcp-inspector --apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive
```

Open its `http` endpoint in the dashboard, connect to the preconfigured StepWise
server, and select **Tools**. Aspire supplies the MCP URL, certificate trust, and
allocated ports. Inspector requires Node.js 22.19+ on the Node 22 line and uses
the version pinned in the root package. It starts only when requested and can be
stopped independently with `aspire resource mcp-inspector stop --apphost
StepWise.AppHost/StepWise.AppHost.csproj --non-interactive`.

### Tests

Tests that require a real inference model use the xUnit trait
`[Trait("Category", "RealInference")]` on their test class. CI excludes this category;
local unfiltered runs still include it. Lightweight inference tests using stub
responses and PostgreSQL integration tests remain in CI. Add the same trait to
future tests that require a real model.

Ordinary integration tests explicitly disable semantics and supply no embedding
connection. Integration tests start randomized, disposable PostgreSQL resources
through Aspire;
semantic integration tests also start the pinned TEI CPU container and reuse the
`stepwise-test-tei-models` Docker volume. The first semantic test run downloads the
container image and model. Tests do not require services on fixed localhost ports,
the full AppHost stack, Vite, or a TLS certificate. Run these hosted tests separately
from interactive Aspire smoke checks in the same worktree: their temporary AppHosts
share the project discovery path and can otherwise confuse CLI resource selection.

```bash
# Routine CI checks (no real model)
dotnet test StepWise.sln --configuration Debug --filter "Category!=RealInference"

# Real-model integration tests on your workstation
dotnet test StepWise.Server.Tests/StepWise.Server.Tests.csproj --configuration Debug --filter "Category=RealInference"

# All .NET tests, including real-model integration tests
dotnet test StepWise.sln --configuration Debug
pnpm --dir StepWise.UI test:run
```

The TypeScript browser suite attaches to a separately running Aspire stack and exercises
the real Vite UI, server, PostgreSQL database, and embedding model. See the
[Playwright package guide](StepWise.Playwright/README.md) for setup, endpoint discovery,
TLS options, commands, and test-data ownership.

### Storybook

Storybook is an on-demand Aspire resource. After starting the AppHost (with
`--isolated` in linked worktrees), start it and discover its allocated HTTP URL:

```bash
aspire resource storybook start --apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive
aspire wait storybook --apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive
aspire describe --format Json --apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive
```

Open the `storybook` resource's URL from the dashboard or describe output. Aspire
assigns separate proxy and process ports in isolated mode and passes the process
port through Storybook's native `SBCONFIG_PORT` environment variable. Storybook
does not wait for the backend and can be stopped or restarted independently:

```bash
aspire resource storybook stop --apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive
```

For standalone use, run `pnpm --dir StepWise.UI storybook` (HTTP port 6006), or choose a free
port with `pnpm --dir StepWise.UI storybook --port 6007`. Startup disables browser auto-open,
update checks and telemetry so it works unattended without startup
network requests.

Connected stories use the same-origin API and SignalR proxies as the Vite app.
Aspire supplies the selected worktree's server address through its service
reference. Wait for `server` to be healthy before opening connected stories.
Their shared `loadStoryClient` loader signs in as the provisioned **Developer**
persona and selects that user's organization before rendering; no local JWT file
is required. This needs a Debug/Development server with development login enabled.
The login uses the browser's normal StepWise session cookie.

For standalone Storybook, the proxy defaults to `https://localhost:5000`; set
`services__server__https__0` to target another running server. Data-dependent stories
still need appropriate records in that server's database; a fresh isolated database
will produce empty charts and lists.
