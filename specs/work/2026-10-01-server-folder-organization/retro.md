# Retrospective

## Lessons

- Give file relocation and code cleanup separate ownership. Move overlapping files first, then notify the code editor of their destination paths.
- Replacing primary-constructor alias fields requires checking local-variable shadowing. Mail messages, secret lists, and checked-out jobs needed distinct local names.
- Remove unused injections exposed by alias removal when they have no runtime purpose; retain derived options snapshots and live accessors where they carry semantics.
- Preserve namespaces and model declarations during physical consolidation so folder cleanup does not require schema changes.

## Suggested follow-ups

- Review unused gRPC and Kubernetes scaffolding independently of physical organization.
- Decide whether Quartz persistence is still needed before considering removal; its models remain part of the database schema.
