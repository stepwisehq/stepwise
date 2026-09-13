# StepWise

## Architecture

- [Server feature conventions](specs/server-feature-conventions.md)

- [Workflow engine](server/src/Orchestration/README.md)
- [Workflow engine architectural review](specs/workflow-engine-architecture-review.md)

## Setup

### Pre-requisites

* NodeJS 18 recommended installed via [nvm](https://github.com/nvm-sh/nvm)
* [pnpm](https://pnpm.io/installation): Run `npm install -g pnpm` after
installing NodeJS
* [.Net 7.0](https://dotnet.microsoft.com/en-us/download)
* [Entity Framework Core Tools](https://learn.microsoft.com/en-us/ef/core/cli/dotnet)
* [Autorest](https://github.com/Azure/autorest/blob/main/docs/install/readme.md)
for generating the TypeScript client
* Docker and Compose
* [mkcert](https://github.com/FiloSottile/mkcert)

### Setup steps

From `./`:
* Run `mkcert -key-file stepwise.local.key -cert-file stepwise.local.crt stepwise.local localhost 127.0.0.1`
* Run `pnpm install`
* `dotnet restore` from the project root.

From `./server`:
* Run `docker compose up -d` to start the postgress container.
* Run `dotnet ef database update` to update the datbase schema.
* Run `dotnet watch` to start the server with hot-reload enabled.

From `./ui` in a separate terminal:
* Run `pnpm dev` to start the Vite development server
* Alternatively run `pnpm storybook` to start storybook
