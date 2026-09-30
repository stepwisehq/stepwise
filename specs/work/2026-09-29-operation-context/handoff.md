# Future-session handoff

Read `specs/work/2026-09-29-operation-context/README.md` and the repository's `AGENTS.md` before making changes.

Investigate and design the proposed unified operation context. The goal is one canonical scoped source for actor, selected organization, and operation origin across HTTP, SignalR, and background work, with optional narrow interfaces projected from it.

Preserve these boundaries:

- The context carries selection and actor information; it does not authorize resources.
- Persisted resources remain authoritative for ownership.
- Explicit route organization scope remains endpoint-defined and must not be silently replaced by a header value.
- Preserve trusted cross-organization background processing and avoid global tenant filters.
- Do not inject a large ambient context into every domain service or create a mutable property bag.
- Preserve the existing organization-claim authorization model.

Begin with the investigation and open questions in the work record. Propose a concrete model and migration sequence before implementation, and keep any implementation incremental and behavior-preserving. Use `-m:1` for dotnet commands and pnpm for UI work. Do not commit, push, or open a PR unless asked.
