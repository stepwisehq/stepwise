# CI build and container publication repair

Status: Implementation complete; local validation passed. Hosted CI and registry publication verification pending an authorized push/merge.

## Agreed scope

- Categorize real-model xUnit tests as `Category=RealInference` and exclude them from routine CI; retain unfiltered local execution.
- Fix the lightweight inference stub host's inherited HTTPS configuration, keeping it in CI.
- Preserve PostgreSQL tests, frontend checks, Release packaging, image smoke checks, and existing main/tag-only Docker Hub publication.
- Remove single-node MSBuild flags from CI after verifying unrestricted execution works. Sandbox-specific guidance is unchanged.
- No inference infrastructure tuning, test-project split, production TLS/timeout changes, or pipeline rewrite.

## Evidence

PR #126 run [47740166288](https://github.com/stepwisehq/stepwise/actions/runs/47740166288) and main run [47740505939](https://github.com/stepwisehq/stepwise/actions/runs/47740505939) passed frontend checks, failed .NET tests, and skipped images. Failures included the inference stub's untrusted HTTPS certificate and real TEI embedding timeouts.

The last successful main publication inspected was [37523187246](https://github.com/stepwisehq/stepwise/actions/runs/37523187246), October 6. Docker Hub `latest` and `sha-256fa51c4d781a7ea6bf540c67d9cce5836f32cd` matched digest `sha256:6dabdba27e90c6342c61cbe596df9b6fb6205c4d69c15ea793aafa9f26d825b1` when investigated. Current credentials remain unverified.

## Validation plan

1. Restore/build without the single-node restriction.
2. Verify category discovery and execute the CI-filtered suite while observing container events to confirm TEI is not started.
3. Verify the real-model category remains discoverable for local execution; no inference behavior changed.
4. Publish Release, build the root Docker image, and run the existing packaged-image smoke check.
5. Independently review correctness and simplicity with fresh reviewers.
6. After an authorized push/merge, verify hosted checks and Docker Hub SHA/latest digests. No merge or registry push is authorized by this implementation task.

## Validation results

- Final sequential filtered solution run passed: 413 tests passed (14 Core, 245 Server, 154 integration), 3 existing skips, no failures. No single-node flag was used.

- Explicit two-node restore (`-maxcpucount:2 -noAutoResponse`) passed in the unrestricted environment.
- All 13 lightweight inference tests passed after adding a writable in-memory provider to the isolated host.
- Real-model category discovery lists all 12 semantic integration test cases. These tests were not executed; their behavior and fixture are unchanged.
- Initial filtered integration execution passed 154 tests and Docker creation events showed only pgvector containers, no TEI/model container.
- Release publish (including UI build), root Docker image build, and existing image smoke script passed. Smoke covered Production API, database migrations/initialization/pgvector, SPA assets, and non-root executable.
- Existing compiler/frontend warnings remain; no unrelated cleanup was performed.
- An overlapping Debug test/Release publish attempt aborted due to shared restore artifacts. Final validation reruns those operations sequentially.

## Reviews

Two independent reviewers accepted the revised trait/filter plan. They clarified that listing tests proves selection, whereas actual execution and container activity establish that TEI is not started.

Two fresh independent implementation reviewers found no scope/simplicity or correctness issues. Runtime validation caught the missing writable provider after configuration clearing; the correction passed targeted tests and a focused correctness re-review. No new permanent plumbing tests were added.
