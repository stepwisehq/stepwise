# Orchestration design principles

Status: complete\
Started: 2026-09-13\
Scope: document the architect's organizing principles in the orchestration README

## Outcome

Added an opening organizing-principles section covering paused-by-default execution, signal-driven resumption from durable state, and debugging and iteration without restarting successful work. Captured retry and historical fork goals while distinguishing them from implemented resumption and data retention. Organized the README from purpose and three concise guiding principles into architecture, execution lifecycle, step behavior, debugging and recovery, and implementation details. Placed definition pinning and component ownership under architecture, reentrancy guarantees under concurrency, and retry/fork capabilities under debugging and recovery.

## Phases and validation

- Read the README, run interpreter, orchestration service, and task monitor; checked breakpoint references and current API coverage.
- Reviewed the complete document for reading flow, section ownership, and duplication after the architect requested an editorial pass.
- Updated documentation only; reviewed wording against the architect's intent and current implementation. The initial editorial pass required no runtime tests; the subsequent sanity check ran the existing orchestration suite.
- `git diff --check` passed.

## Code reconciliation

[Source-backed reconciliation](reconciliation.md) checks the principles against the interpreter, service, worker, EF mapping, and existing tests. Clarified the specific signal entry points, incomplete historical input/output retention, and missing failed-step reset/rescheduling behavior in the feature README.

Validation: 23 orchestration tests passed, 1 skipped, 0 failed. These tests use in-memory aggregates and do not verify database reload or task delivery. No runtime code was changed.

## Review

Self-reviewed for a clear separation of design intent and present capabilities, particularly historical state retention and task repeatability.

Lessons and suggested follow-ups are recorded in [retro.md](retro.md).
