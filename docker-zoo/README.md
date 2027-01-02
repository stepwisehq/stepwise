# Docker Zoo

Runnable local-development exhibits, inspired by [Rundeck's Docker Zoo](https://github.com/rundeck/docker-zoo).
For most demos, choose [OpenRouter](./openrouter/README.md): no local build or GPU
is needed. Semantic search runs locally without an API key; the embedding model
downloads on first run. Add an OpenRouter key to enable Assistant chat. Choose
[no-inference](./no-inference/README.md) if you want no model downloads.
These are local examples with a sample database password, not production deployments.

| Exhibit | Search | Assistant | Inference prerequisites |
| --- | --- | --- | --- |
| [openrouter](./openrouter/README.md) | Local CPU TEI embeddings | OpenRouter, on with key | Model download; CPU TEI; optional chat API key |
| [no-inference](./no-inference/README.md) | PostgreSQL keyword search | Off | None |
| [local-semantic](./local-semantic/README.md) | Local CPU TEI embeddings | Off | Model download; CPU TEI |
| [local-inference](./local-inference/README.md) | Local CPU TEI embeddings | Local Qwen/vLLM | NVIDIA GPU with CDI support |

All four include PostgreSQL 18 with pgvector and pinned `grafana/otel-lgtm:0.42.0`.
Each named exhibit is intentionally self-contained: its readable `docker-compose.yml`
includes the full stack, alongside `.env.dist`, `.gitignore`, and a local README.
Copy one folder anywhere and customize it independently. Common service definitions
are deliberately duplicated so examples have no parent-file dependencies, generator,
or build tooling. Use Docker Compose v2 (2.20.0 or newer for the legacy alias).

All examples default to the published [StepWise image](https://hub.docker.com/r/stepwisehq/stepwise)
`stepwisehq/stepwise:latest`; Compose pulls it when starting, with no build or image
selection required. The published application image currently targets Linux/amd64.
Use an amd64 host (or working amd64 emulation); selecting an arm64 TEI image alone
does not make the whole stack native to arm64. See each exhibit for inference prerequisites.

## Run an example

For example, from the repository root:

```bash
cd docker-zoo/openrouter
test -f .env || cp .env.dist .env
# Optional: edit .env and set OPENROUTER_API_KEY before starting.
docker compose up -d --wait --wait-timeout 900
```

To refresh the published image later, run `docker compose pull stepwise`, then rerun
`docker compose up -d --wait --wait-timeout 900` (use 1800 for local inference).
Skip the pull when using a local-only image.

## Optional local build

From the repository root, with Node.js, pnpm, .NET 11, and Docker installed:

```bash
pnpm install
dotnet publish StepWise.Server/StepWise.Server.csproj -m:1 --configuration Release
docker build -t stepwise .
```

The repository Dockerfile packages the existing Linux x64 publish output; this build
requires an amd64 Docker host (or working amd64 emulation). In your chosen exhibit's
`.env`, replace `STEPWISE_IMAGE=stepwisehq/stepwise:latest` with `STEPWISE_IMAGE=stepwise`
to use this local build, then run `docker compose up -d --wait --wait-timeout 900`
(use 1800 for local inference). You can also select another compatible image with
`STEPWISE_IMAGE`.

## Application access

Open StepWise at http://localhost:5000 and Grafana at http://localhost:3001
(default login `admin` / `admin`). `.env` can override `STEPWISE_IMAGE`,
`STEPWISE_PORT`, and `GRAFANA_PORT`. Both published ports bind only to loopback;
PostgreSQL, OTLP, and model endpoints stay private to the Compose network.
On a fresh database, StepWise asks you to create the initial administrator with an email
address and password, then signs you in. No SMTP configuration is required. The first
visitor claims the installation, so complete setup before exposing it beyond localhost.
Public registration remains disabled by default. Restarting with the same database
retains the account and shows the normal login screen.

The setup account can sign in without verifying its email. Email password recovery
requires a verified address as well as configured mail; configuring SMTP alone does
not enable recovery for this initial account.
Startup applies database migrations automatically.

## Verify telemetry

Run `docker compose ps`, then open StepWise and perform application work to generate
telemetry. In Grafana **Explore**, select Loki for application logs, Tempo for traces,
and Prometheus for metrics. Try these queries:

- Loki: `{service_name="stepwise"}` — application log records.
- Tempo (TraceQL): `{resource.service.name="stepwise"}` — request and database traces.
- Prometheus: `dotnet_process_memory_working_set_bytes{service_name="stepwise"}` — server memory usage.

Allow roughly a minute for metric export. Make an ordinary application request;
health checks are excluded from request tracing. Compose waits for LGTM's upstream
readiness marker before starting StepWise.

The server sends its existing OpenTelemetry logs, traces, and metrics directly to
`http://lgtm:4317` using OTLP/gRPC. There is no Docker log scraping, dashboard
provisioning, privileged agent, or host OTLP port. LGTM stores Grafana, Prometheus,
Loki, and Tempo data under `/data` in the persistent `stepwise-lgtm` volume; paths
match the [pinned upstream configuration](https://github.com/grafana/docker-otel-lgtm/tree/v0.42.0/docker).
LGTM is intended for development, demos, and testing, as described by
[upstream](https://github.com/grafana/docker-otel-lgtm#readme).

## Search and model caches

Semantic exhibits use the existing supported Nomic contract: OpenAI-compatible
`/v1`, model `nomic-ai/nomic-embed-text-v1.5`, finite 768-dimensional vectors, pinned
revision `e9b6763023c676ca8431644204f50c2b100d9aab`. TEI CPU 1.9.4, batch limits, and
readiness match Aspire. First startup downloads models from Hugging Face; allow
several minutes. `stepwise-tei-models` caches embeddings, and local inference also
caches Qwen in `stepwise-assistant-models`. The app waits for model health checks.
For arm64 TEI, set `TEI_TAG=cpu-arm64-1.9.4` in `.env`; the default is `cpu-1.9.4`.
This changes only the embeddings container, not the application image architecture.

Keyword-only operation needs no inference endpoint or model container. PostgreSQL
still uses pgvector because application mappings and migrations are unconditional.
Publishing while semantic search is off removes old vectors for that document;
metadata-only edits preserve vectors. Re-enabling semantic search reuses unchanged
vectors; republish documents changed while disabled to regenerate vectors. There is
no automatic backfill.

Assistant is off in exhibits without chat. OpenRouter's `.env.dist` derives assistant
enablement from `OPENROUTER_API_KEY`: missing or blank keeps it off; supplying a key
enables chat. Override `ASSISTANT_ENABLED=false` to keep it off with a key.
No application or Aspire configuration changes are required.

## Stop, switch, and preserve data

Within an exhibit, `docker compose down` stops it and **keeps** its data and model
caches. Each folder gets its own Compose project and volumes. Stop the current
exhibit before starting another on the default ports, or give the other exhibit
unique ports in `.env`. Running examples separately does not share their databases.

The former `docker compose -f docker-zoo/docker-compose.yml up` command remains a
local-semantic compatibility alias. Unlike the named exhibits, this alias is **not
portable**: it includes `./local-semantic/docker-compose.yml` and requires that
repository layout. It preserves its `docker-zoo` project name
and existing `docker-zoo_stepwise-postgres18` volume. To move that database to the
new folder entrypoint, first stop the old project **without `-v`**, then run from
`local-semantic` with the old project name:

```bash
docker compose -f docker-zoo/docker-compose.yml down
cd docker-zoo/local-semantic
docker compose -p docker-zoo up -d --wait --wait-timeout 900
```

Keep using `-p docker-zoo` for subsequent commands against that migrated stack
(or set `COMPOSE_PROJECT_NAME=docker-zoo` in its `.env`). Never run both entrypoints
concurrently against the same project/volume. The repository-root
[docker-compose.yml](../docker-compose.yml) remains separate and unchanged.

PostgreSQL 18 mounts `/var/lib/postgresql` and uses `stepwise-postgres18`.
Older PostgreSQL 14 `stepwise-postgres` data is intentionally not reused: back it up
and use a supported migration such as logical dump/restore. Keep the old volume
until migration is verified; never attach PostgreSQL 14 data to PostgreSQL 18.

**Destructive reset:** `docker compose down -v` deletes that project's database,
telemetry, and model caches. Use only for disposable data you intend to remove.
For isolated validation, choose a distinct project name such as
`docker compose -p stepwise-validation up -d --wait --wait-timeout 900` and use the
same `-p` for cleanup.
