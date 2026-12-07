# Local embeddings and OpenRouter chat

Requires CPU TEI and initial Hugging Face access, but no local GPU. On arm64 set `TEI_TAG=cpu-arm64-1.9.4`. No OpenRouter key is needed to boot: semantic search works and the assistant defaults off.

## Run this example

This folder is self-contained: copy the entire folder (including `.env.dist` and
`.gitignore`) anywhere, then customize its `docker-compose.yml` directly. No parent
Compose files, overlays, or repository checkout are required. Install Docker Engine
and Docker Compose v2. These examples use a sample database password for local
experimentation, not production.

You need an existing compatible StepWise application image, available locally or
pullable from your registry. After copying `.env.dist` to `.env`, set `STEPWISE_IMAGE`
to that image's name/tag before starting. The default `stepwise` assumes you have
built or loaded it locally; it is not a published image supplied by this example.
Use an image compatible with your host architecture (or working emulation). In the
source repository, the optional [build instructions](../README.md#build-once)
produce an amd64 image.

From this folder:

```bash
cp .env.dist .env
# Edit .env: set STEPWISE_IMAGE to your prebuilt image and any other overrides.
docker compose up -d --wait --wait-timeout 900
```

Open StepWise at http://localhost:5000 and Grafana at http://localhost:3001
(`admin` / `admin`). Override ports and image in `.env` before startup.
Both published ports bind to loopback only; database, OTLP, and model endpoints
stay inside the Compose network. Startup applies database migrations automatically.
Configure accounts and mail for your deployment; public registration is disabled by default.

Models download from Hugging Face on first startup; allow several minutes and
enough RAM for CPU TEI. The pinned Nomic model produces 768-dimensional embeddings;
`stepwise-tei-models` preserves the download across restarts. On arm64 use
`TEI_TAG=cpu-arm64-1.9.4` (default `cpu-1.9.4` is amd64).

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
`qwen/qwen3.5-4b`); model availability and billing are controlled by OpenRouter.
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
