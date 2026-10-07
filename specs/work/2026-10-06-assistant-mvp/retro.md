# Assistant MVP notes

- Keep MCP transport identity separate from the application assistant. Reusing tool
  implementations under the HTTP request's DI scope preserves authorization without
  connecting the assistant to the fixed-account MCP endpoint.
- The official Agent Framework AG-UI route helper captures a single agent. The
  public AG-UI stream adapters work directly with a scoped agent and avoid extra
  session infrastructure for this MVP.
- Pin `@ag-ui/client` to the version supported by assistant-ui's AG-UI adapter.
  The adapter currently depends on 0.0.59; installing 1.0.2 alongside it produced
  incompatible message types.
- For missing system dependencies, ask the user to install packages through apt.
  The user has root access and prefers normal package management over user-local
  extraction. A temporary user-local NVIDIA toolkit/CDI setup was removed.
- Rootless Docker 29 supports CDI, including system specifications. Requesting
  `nvidia.com/gpu=all` explicitly avoids ambiguous vendor selection with `--gpus all`.
- A running rootless Docker daemon may not see newly created system CDI directories
  until restarted. The installed toolkit and generated specification alone were
  insufficient in this WSL environment.
- Validate with the actual AG-UI JavaScript client. The .NET SDK emitted null
  optional event fields that its client schema rejects; a JSON metadata modifier
  scoped to AG-UI types omits those fields without altering other API responses.
- The shell is a persistent application frame. The October 2 route/store ID guard
  introduced an unintended unmount; moving that guard into the content preserved
  unnecessary coupling. Keep route synchronization at the routing boundary without
  treating a transient ID mismatch as data loading or unmounting content.
- Feature availability and runtime lifecycle belong in the feature. Register utility
  actions through the existing utility-bar store instead of teaching the shell or bar
  about assistant-specific state. Use normal imports unless loading requirements call
  for a different approach.

Potential follow-ups after trying the MVP: decide whether saved conversations or
explicit draft editing would be useful. Neither is included now.
