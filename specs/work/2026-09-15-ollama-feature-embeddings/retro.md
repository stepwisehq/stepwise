# Retrospective: Ollama feature embeddings

Using an explicit `feature-embeddings` resource name decouples the application connection name from the concrete Ollama model and tag. The AppHost can later change model versions without forcing configuration-key churn in semantic-search code.

The toolkit's model resource is the right dependency boundary: its health check stays unhealthy until the model download finishes, so `WaitFor(featureEmbeddings)` prevents the server from starting with an Ollama endpoint that cannot yet serve embeddings. Giving the data volume the fixed `stepwise-ollama-models` name lets every worktree share that cache instead of generating an AppHost-specific volume.

Runtime validation confirmed that `nomic-embed-text:v1.5` produces 768-dimensional vectors. Application-side `IEmbeddingGenerator` registration belongs with the semantic-search feature when that feature is implemented, rather than adding an unused client dependency now.
