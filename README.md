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
* [mkcert](https://github.com/FiloSottile/mkcert)

### Setup steps

From `./`:
* Run `mkcert -key-file stepwise.local.key -cert-file stepwise.local.crt stepwise.local localhost 127.0.0.1`
* Run `pnpm install`
* Run `dotnet restore StepWise.sln -m:1`.

The certificate files are ignored by Git and must exist in every linked worktree that
runs the full app. The server applies migrations and provisions development users when
it starts.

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

### Tests

Integration tests start randomized, disposable PostgreSQL resources through Aspire;
they do not require a database on localhost:5432. These tests do not start the full
AppHost stack or Vite and do not require the local TLS certificate.

```bash
dotnet test StepWise.sln -m:1 --configuration Debug --no-restore
pnpm --dir ui test:run
```

Storybook remains available with `pnpm --dir ui storybook`.
