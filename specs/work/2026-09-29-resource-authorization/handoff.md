# Historical implementation handoff prompt

Implementation completed on 2026-09-30. See [README.md](./README.md) for the final scope and validation record.

Implement the resource authorization plan in `specs/work/2026-09-29-resource-authorization/README.md`. Read that plan and the repository's AGENTS.md before changing code, and inspect the current branch for existing work.

Keep the current simplified model: login issues organization membership claims, and resource authorization checks those claims against the actual resource's organization. Do not add database membership checks on every operation, per-user SignalR groups, membership migrations, new roles, or immediate revocation infrastructure. Preserve trusted background processing.

I want to be looped in on each authorization fix. Work on one coherent fix at a time:

1. Briefly explain the gap and intended correction before editing; no extra pre-edit approval is needed.
2. Implement that fix with focused tests for authorized success, unauthorized denial, and absence of unauthorized side effects.
3. Update the work record with changed files, actual validation results, and review status.
4. Show me the completed fix, why it fits the existing claim model, and how it was tested. Then pause for my review before starting the next independent fix. Address my feedback first.

Start with the regression test foundation and the first authorization fix in the plan. Do not implement the entire plan in one pass or run parallel implementation agents ahead of these checkpoints. Use the repository's existing authorization handlers and real PostgreSQL integration fixture, run dotnet commands with -m:1, and use pnpm for UI work. Do not commit, push, or open a PR unless I ask.
