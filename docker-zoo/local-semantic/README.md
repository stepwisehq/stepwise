# Local CPU semantic search

Allow network access to Hugging Face for the first Nomic download and enough RAM for CPU TEI. On arm64 set `TEI_TAG=cpu-arm64-1.9.4` in `.env`. The assistant stays off.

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

Publish a document, then try a related-meaning search. `docker compose ps` should show healthy PostgreSQL and TEI; there is no chat-model container.

In Grafana **Explore**, select each data source and try:

- Loki: `{service_name="stepwise"}` for application logs.
- Tempo (TraceQL): `{resource.service.name="stepwise"}` for request/database traces.
- Prometheus: `dotnet_process_memory_working_set_bytes{service_name="stepwise"}` for memory usage.

Make an ordinary application request to generate telemetry; health checks are not
traced. Allow roughly a minute for metric export. StepWise sends logs, traces, and
metrics to LGTM over private OTLP/gRPC. LGTM is a development/demo telemetry stack,
with persistent data in the `stepwise-lgtm` volume.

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
