# Signal typing and wiring

Status: complete.

## Scope

- Complete the signaling scaffold as StepWise infrastructure.
- Compose typed wire contracts from each feature's service registration.
- Register the bus and PostgreSQL transport in application startup.
- Wire Documents as the first consumer: remote commit notifications reload saved
  commits and relay them to authorized local SignalR write groups.
- Preserve local delivery and existing duplicate-commit acknowledgement behavior.

## Validation and review

- Existing SignalBus tests: 10 passed.
- Document hub integration tests: 13 passed, including real PostgreSQL-to-SignalR
  delivery from a separately registered service provider.
- `dotnet test StepWise.Server/StepWise.Server.csproj -m:1 --filter FullyQualifiedName~SignalBus` — passed.
- `dotnet test StepWise.Server.Tests/StepWise.Server.Tests.csproj -m:1 --no-restore --filter FullyQualifiedName~DocHubAuthorizationTests` — passed.
- `git diff --check` — passed.
- Existing compiler warnings remain; no manual browser smoke check was performed.
- Review focuses on feature ownership, post-commit publication, echo prevention,
  pooled connection cleanup, and hosted-service shutdown.

See the [signaling guide](../../../StepWise.Server/src/Signaling/README.md) for
registration examples and the best-effort delivery contract.
