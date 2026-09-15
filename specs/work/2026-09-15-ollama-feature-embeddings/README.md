# Ollama feature embeddings

Status: complete  
Started: 2026-09-15  
Scope: add an Aspire-managed Ollama embedding model for future feature semantic search work.

## Implementation

- Add the Aspire Community Toolkit Ollama hosting integration at the version compatible with Aspire 13.5.
- Run Ollama with the fixed `stepwise-ollama-models` data volume so every local worktree reuses the same downloaded models.
- Add `nomic-embed-text:v1.5` as the explicitly named `feature-embeddings` model resource.
- Reference the model from the server and wait for its model health check before server startup.

Application-side embedding generation and semantic-search storage/query behavior remain outside this infrastructure change.

## Validation

- `dotnet restore StepWise.sln -m:1` completed successfully.
- `dotnet build StepWise.sln --no-restore -m:1` completed with no errors. Its 21 warnings predate this change.
- `aspire start --isolated` started the real AppHost, and `aspire wait feature-embeddings` reported the model healthy.
- Aspire reported both the Ollama server and `feature-embeddings` healthy, attached the shared `stepwise-ollama-models` data volume, injected `ConnectionStrings__feature-embeddings` into the server, and recorded the server's reference/wait relationships.
- A live Ollama `/api/embed` request using `nomic-embed-text:v1.5` returned one 768-dimensional embedding.
- After stopping and recreating the isolated AppHost, the same shared volume was mounted and the model reached healthy in 0.9 seconds without another download.
- `aspire wait server` reported the dependent server healthy, and the isolated AppHost stopped cleanly after validation.
