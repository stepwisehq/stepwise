# StepWise

## Architecture

- [Server feature conventions](specs/server-feature-conventions.md)

- [Workflow engine](server/src/Orchestration/README.md)
- [Workflow engine architectural review](specs/workflow-engine-architecture-review.md)

## Setup

### Pre-requisites

* NodeJS 20 or later installed via [nvm](https://github.com/nvm-sh/nvm)
* [pnpm](https://pnpm.io/installation): Run `npm install -g pnpm` after
installing NodeJS
* [.NET 10](https://dotnet.microsoft.com/en-us/download)
* [Aspire CLI](https://aspire.dev/get-started/install-cli/)
* [Entity Framework Core Tools](https://learn.microsoft.com/en-us/ef/core/cli/dotnet)
* [Autorest](https://github.com/Azure/autorest/blob/main/docs/install/readme.md)
for generating the TypeScript client
* Docker

### Setup steps

From `./`:
* Run `aspire certs trust` once per development machine.
* Run `pnpm install`
* Run `dotnet restore StepWise.sln -m:1`.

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

The server applies migrations and provisions development users when it starts.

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

Inspect the allocated endpoints and wait for readiness before using them:

```bash
aspire wait server --apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive
aspire wait ui --apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive
aspire describe --format Json --include-hidden --apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive
```

Resource restarts retain the running database. Stop only the AppHost selected by its
project path when finished:

```bash
aspire resource server restart --apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive
aspire resource ui restart --apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive
aspire stop --apphost StepWise.AppHost/StepWise.AppHost.csproj --non-interactive
```

Aspire supplies the UI's HTTPS configuration. Running `pnpm --dir ui dev` directly
uses HTTP; use Aspire for the full HTTPS development environment.

### Tests

Integration tests start randomized, disposable PostgreSQL resources through Aspire;
they do not require a database on localhost:5432. These tests do not start the full
AppHost stack or Vite and do not require a TLS certificate.

```bash
dotnet test StepWise.sln -m:1 --configuration Debug --no-restore
pnpm --dir ui test:run
```

Storybook remains available with `pnpm --dir ui storybook`.
