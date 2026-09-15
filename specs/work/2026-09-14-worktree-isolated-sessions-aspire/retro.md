# Retrospective: worktree-isolated Aspire sessions

The durable boundary is the AppHost mode, not the worktree path. Reading
`DcpPublisher:RandomizePorts` kept the normal resource graph intact while allowing the
same source to become fully disposable under both `aspire start --isolated` and Aspire's
testing builder.

PostgreSQL 18 declares `/var/lib/postgresql` as an image volume. Omitting
`WithDataVolume()` alone would therefore leave storage behavior to the container runtime.
Mounting that path as tmpfs in randomized mode made the contract explicit and produced
containers with no Docker volume mounts; repeated successful and failing runs left the
volume inventory unchanged.

The in-process HTTP suite and closed-box distributed-app suite have different useful
ownership boundaries. Reusing the existing `WebApplicationFactory` with a PostgreSQL-only
Aspire fixture keeps those tests fast and preserves their service substitutions. The
one-time real-AppHost smoke validated routing, TLS, resource restart, development login,
and WebSocket transport forwarding (not successful protocol negotiation or a working
Blazor circuit). After that validation, the user chose to remove the orchestration
suite and rely on CI/CD and local development for ongoing full-app feedback. The focused
database-isolation check remains alongside the HTTP integration tests.

Review found a successful-sibling resource leak when concurrent startup was awaited
before entering `try/finally`. Resource ownership must include the combined await,
not just resource use. The focused failure regression now covers that boundary with a
real database and an injected sibling failure. Review also clarified that fresh data,
transport reachability, and successful registration do not independently prove volume
cleanup, protocol negotiation, or per-instance SMTP delivery.

The largest incidental finding was shutdown quality: two existing hosted services throw
on cancellation, so a stopped server reaches Aspire's `Unknown` state. Restart still
works and data is retained, but those services should eventually treat host cancellation
as normal completion. A future focused change can fix that without reopening database or
port isolation.
