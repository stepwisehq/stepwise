# Local embeddings and OpenRouter chat

Requires CPU TEI and initial Hugging Face access, but no local GPU. No OpenRouter key is needed to boot: semantic search works and the assistant defaults off.

## Run this example

This folder is self-contained: copy the entire folder (including `.env.dist` and
`.gitignore`) anywhere, then customize its `docker-compose.yml` directly. No parent
Compose files, overlays, or repository checkout are required. Install Docker Engine
and Docker Compose v2. These examples use a sample database password for local
experimentation, not production.

Compose pulls the published [StepWise image](https://hub.docker.com/r/stepwisehq/stepwise)
`stepwisehq/stepwise:latest` by default; no source checkout, build, or image selection
is needed. The published application image currently targets Linux/amd64, so use an
amd64 host (or working amd64 emulation). To use a different image, set `STEPWISE_IMAGE`
in `.env`. For a source build tagged `stepwise`, explicitly set `STEPWISE_IMAGE=stepwise`;
the optional [build instructions](../README.md#optional-local-build) show how.

From this folder:

```bash
test -f .env || cp .env.dist .env
# Optional: edit .env and set OPENROUTER_API_KEY before starting.
docker compose up -d --wait --wait-timeout 900
```

Open StepWise at http://localhost:5000 and Grafana at http://localhost:3001
(`admin` / `admin`). Override ports and image in `.env` before startup.
To refresh the published image later, run `docker compose pull stepwise`, then rerun
`docker compose up -d --wait --wait-timeout 900`. Skip the pull when using a local-only image.
Both published ports bind to loopback only; database, OTLP, and model endpoints
stay inside the Compose network. Startup applies database migrations automatically.
On a fresh database, StepWise asks you to create the initial administrator with an email
address and password, then signs you in. No SMTP configuration is required. The first
visitor claims the installation, so complete setup before exposing it beyond localhost.
Public registration remains disabled by default. Restarting with the same database
retains the account and shows the normal login screen.

The setup account can sign in without verifying its email. Email password recovery
requires a verified address as well as configured mail; configuring SMTP alone does
not enable recovery for this initial account.

Models download from Hugging Face on first startup; allow several minutes and
enough RAM for CPU TEI. The pinned Nomic model produces 768-dimensional embeddings;
`stepwise-tei-models` preserves the download across restarts. On arm64 use
`TEI_TAG=cpu-arm64-1.9.4` (default `cpu-1.9.4` is amd64). This changes only TEI;
it does not make the published amd64 StepWise image native to arm64.

## Verify

Publish and search a document. After supplying valid provider credentials, open **Assistant** and send a message. There is no local chat-model container.

In Grafana **Explore**, select each data source and try:

- Loki: `{service_name="stepwise"}` for application logs.
- Tempo (TraceQL): `{resource.service.name="stepwise"}` for request/database traces.
- Prometheus: `dotnet_process_memory_working_set_bytes{service_name="stepwise"}` for memory usage.

Make an ordinary application request to generate telemetry; health checks are not
traced. Allow roughly a minute for metric export. StepWise sends logs, traces, and
metrics to LGTM over private OTLP/gRPC. LGTM is a development/demo telemetry stack,
with persistent data in the `stepwise-lgtm` volume.

## Enable chat

Set `OPENROUTER_API_KEY` to your real key in `.env`, then rerun
`docker compose up -d --wait --wait-timeout 900`. The supplied template derives
`ASSISTANT_ENABLED` from the key: absent or blank means off, nonblank means on.
Keep the derived setting after the key, or set `ASSISTANT_ENABLED=false` explicitly
to keep chat off even with credentials. Exported environment variables override
`.env`, so clear any old `ASSISTANT_ENABLED` override when using the derived default.

Select a tool-capable provider model with `OPENROUTER_MODEL` (default
`deepseek/deepseek-v4.1-flash-1214`, DeepSeek V4.1 Flash 1214); model availability
and billing are controlled by [OpenRouter](https://openrouter.ai/models). Existing
copies of `.env` retain their model override: update `OPENROUTER_MODEL` or clear
it to use the Compose default.
Credentials stay server-side. A nonblank key is not proof of valid credentials:
invalid or expired keys remain visible as provider failures, not silent disablement.

Unset or blank keys become the nonblank placeholder `local` in the server's
connection settings because the application validates configured connections even
while chat is off. The placeholder is never used by the assistant while disabled.
Without a copied `.env` template, chat defaults off; copy the template to get the
key-driven default. Recreate the service after configuration changes.

## Stop and reset

`docker compose down` keeps this project's database, telemetry, and any model-cache
volumes. **Destructive:** `docker compose down -v` removes them. The folder name
normally determines the Compose project name, so moving/renaming it starts separate
data unless you keep the same `-p` project name. Stop another example first or use
unique ports in `.env`; examples do not share databases by default.

PostgreSQL 18 uses `stepwise-postgres18` mounted at `/var/lib/postgresql`. Never
attach PostgreSQL 14 data to it; use logical dump/restore for an older database.
If migrating the repository's legacy entrypoint, follow the optional
[data migration guide](../README.md#stop-switch-and-preserve-data).
