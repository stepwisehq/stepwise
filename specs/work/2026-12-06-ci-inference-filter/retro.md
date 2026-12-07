# Retrospective

- Use xUnit traits and runner filters to select infrastructure-heavy coverage; leave local unfiltered runs unchanged.
- A stub WebApplication can inherit the application's explicit Kestrel endpoints, which override UseUrls. Clear inherited sources and add a writable in-memory source before setting the isolated HTTP URL.
- Run Debug validation and Release publish sequentially: their configuration-dependent restore artifacts share intermediate paths. An overlapping local validation attempt aborted its test host; the actual workflow already sequences these operations.
- Multi-node restore works in this unrestricted environment. CI does not need the legacy sandbox's single-node restriction; retain sandbox-specific guidance for environments that actually restrict sockets.

## Follow-up

After an authorized push/merge, confirm hosted checks and Docker Hub publication. Local image smoke validation does not prove current registry credentials work.
