# Implementation handoff

Implement the approved [Hey API migration plan](./README.md) in this repository. Read [AGENTS.md](../../../AGENTS.md) and the complete plan first. This handoff authorizes implementation, replacing the earlier planning-only scope.

Execute the phases in order. First build and independently verify a complete Hey API client alongside AutoRest while the application still uses AutoRest. After that milestone passes, migrate the application and remove AutoRest once application validation succeeds. Continue through the full migration; the side-by-side milestone is the first phase, not the final deliverable.

Preserve these agreed decisions:

- Keep StepWiseClient, sw, and store injection. Inherit generated named methods accepting flat arguments, such as sw.pageGet({ orgId, pageId }); do not handwrite endpoint wrappers.
- Pin @hey-api/openapi-ts to 0.99.0. Retain the existing server OpenAPI pipeline and capture a deterministic checked-in snapshot.
- Use Fetch with responseStyle: 'fields' and throwOnError: true in generated defaults and runtime. Stores extract result.data and preserve their existing outward return behavior.
- Centralize API version, selected-organization headers, cookie credentials, and error normalization. Keep selected-organization headers independent of route orgId and keep client instances isolated.
- Preserve upload progress/cancellation with one small XHR adapter beneath the generated Fetch client, sharing generated response parsing, Date transformation, fields envelopes, and error handling. Upload raw File/Blob bytes; the browser supplies Content-Length.
- Keep generated DTO names/public imports where practical. Respect actual enum values and nullability; make localized consumer fixes instead of broad casts or duplicate DTO definitions.
- Preserve schema-declared Date behavior through nested DTOs and leave opaque document/input/response JSON untouched.
- Exclude only FilesController.GetFile from API Explorer/OpenAPI. Preserve the /f/... route and authorization. Do not add a global /api/* filter.

Use pnpm and -m:1 on dotnet commands. Follow repository Aspire skills when managing live infrastructure, discover the worktree's endpoints, and run the plan's generation, client, build, Storybook, OpenAPI, Playwright, and browser checks. Keep the work record status and validation evidence current; record lessons in retro.md. Do not claim browser verification from mocked transport tests. Do not commit, push, open a PR, or deploy unless separately asked.

Make routine implementation decisions autonomously within the approved plan. If the pinned generator exposes a concrete incompatibility, inspect its actual output and resolve it with the smallest maintainable change, recording the decision. Ask only if resolving it would materially change an agreed behavior or scope. Finish by summarizing changes, validation, and any concrete remaining limitations.
