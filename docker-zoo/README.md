# Full application example

Build a Release image from the repository root (Node.js, pnpm, .NET 11 and Docker required):

```bash
pnpm install
dotnet publish StepWise.Server/StepWise.Server.csproj -m:1 --configuration Release
docker build -t stepwise .
docker compose -f docker-zoo/docker-compose.yml up -d --wait --wait-timeout 900
```

Open http://localhost:5000. `STEPWISE_IMAGE` and `STEPWISE_PORT` can override the
image and published port. This example applies migrations on startup and creates a
fresh `stepwise` database. Configure accounts, mail and other application settings
for your deployment; public registration is disabled by default. The sample database
password is for local use.

## Semantic search

The example explicitly enables semantic search in its Release server with
`SW_Search__SemanticEnabled=true`. Base app settings disable semantic search;
`appsettings.Development.json` enables it in the Development environment. These
settings apply to both Debug and Release builds. `Search:SemanticEnabled`
(or `SW_Search__SemanticEnabled`) overrides the default; restart to change modes.

The existing embedding connection is:

```text
ConnectionStrings__feature-embeddings=Endpoint=http://tei:80/v1;Model=nomic-ai/nomic-embed-text-v1.5
```

The endpoint must expose the OpenAI-compatible `/v1` API for the supported Nomic
model, returning finite 768-dimensional vectors. Add `;ApiKey=...` if your external
service needs authentication. Other models/providers/dimensions are unsupported.

The default TEI image version, model revision and batch limits match Aspire. First use
downloads and loads the model into the persistent `stepwise-tei-models` volume;
allow several minutes and network access to Hugging Face. TEI's `/health` readiness
check uses `curl`, which both the amd64 and arm64 CPU images include. Compose waits for
both PostgreSQL and TEI before starting the server.

TEI tags its CPU build per architecture: `cpu-<version>` for amd64 and
`cpu-arm64-<version>` for arm64 hosts (Apple Silicon, ARM Linux, Windows on ARM). Both
produce the same vectors. Compose defaults to the amd64 tag; on arm64, or to upgrade, set
`TEI_TAG` to the tag you want, keeping it on the same version as `Tei:Version` in
`StepWise.AppHost/appsettings.json`. Aspire selects the matching architecture automatically.

For keyword-only operation, edit [docker-compose.yml](./docker-compose.yml):

1. Set `SW_Search__SemanticEnabled` to `"false"`.
2. Remove `stepwise.depends_on.tei` and the embedding connection environment entry.
3. Remove the `tei` service (the unused cache volume declaration may also be removed).

Then run `docker compose -f docker-zoo/docker-compose.yml up -d --wait --remove-orphans`
again to remove the previous TEI container from this project.
Keyword mode needs no inference endpoint, tokenizer, HTTP client or model container.
Publishing still indexes titles and published content for full-text search. Publishing
while disabled removes that document's old vectors atomically. Metadata-only edits
preserve vectors and update ownership. Re-enabling reuses unchanged vectors; documents
published while disabled get new vectors on their next publication. There is no backfill.

## Database and data safety

Both modes require PostgreSQL with pgvector because mappings and migrations stay
unconditional. This example uses `pgvector/pgvector:0.8.1-pg18-trixie`, mounted at
PostgreSQL 18's `/var/lib/postgresql` parent data path.

The new `stepwise-postgres18` volume intentionally does not reuse the old example's
PostgreSQL 14 `stepwise-postgres` volume. Existing data needs a backup and supported
PostgreSQL migration (for example logical dump/restore into the new database).
Keep the old volume until the migration is verified. Do not attach PostgreSQL 14's
data directory to the PostgreSQL 18 image or delete old volumes to resolve startup.

Use a separate Compose project name (`-p stepwise-validation`) for disposable tests;
volume names are project-scoped. `docker compose down` keeps data. Only add `-v` for
validation-owned disposable data you intend to remove.
