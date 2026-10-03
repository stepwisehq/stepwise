# CI/CD build and packaging repair

Status: local implementation and supervising review complete; no open code-review findings. Hosted validation remains outstanding. Final CI-only implementation, cold tests/Release publish and changed-payload image smoke passed. Latest consolidated scope explicitly authorizes the legacy bundle prebuild and withdraws migration. No commit, push, PR, registry publication or deployment performed.

## Current scope correction

The user explicitly corrected the proposed migration: “I don't think anything needs to be moved from prose.” No schema loader or replacement wire types remain. Our Documents extraction, new regression, project-reference removal, solution removal and pnpm membership/lockfile removal have been undone. [The archived source](../../../prose/) is unchanged; our prior local project edits and new local test are absent. The original server reference, registration and callers remain. The supervising/user reversion is intentional and preserved. All prior migration requests are withdrawn.

Preserve shared edits, including legacy Copilot removals and [server AWS script cleanup](../../../server/package.json). Retain independent PR checks, diagnostics, artifact-permission preservation and image smoke/publication work. The consolidated final scope authorizes one CI-only workaround: `pnpm --dir prose build` after frozen install and before .NET tests/publish. This generates the currently referenced bundle before MSBuild evaluates embedded resources; local project/source/runtime wiring remains unchanged. Dependency cleanup is deferred.

## Exact read-only dependency evidence

The server currently references **both** the package and local project in [its project file](../../../server/StepWise.Server.csproj): NuGet `StepWise.ProseMirror` version 0.1.14 at line 65, local `../prose/prose.csproj` at line 66. The package supplies `StepWise.Prose.Model`, transformations, collaboration, SchemaSpec and ProseJson APIs already used by the app.

Read-only inspection of the installed package with `dotnet-inspect` found no exact `StepWise.Prose.ProseMirror` or `StepWise.Prose.ProseOptions` type (search returns only a partial ProseJson match). The package's `StepWise.Prose.Collab.DocMaterial` has Node BaseDoc, List<Collab.ICommit> Commits and Version, with no Schema property. Its ICommit uses List<Step> Steps and setters. Those are distinct from the local JSON contracts using JsonElement BaseDoc/Steps and init properties. This evidence does not establish the user's intended replacement wiring and does not authorize moving anything.

Actual remaining local call sites:

| Call site | Dependency |
| --- | --- |
| [DocumentsFeature](../../../server/src/Documents/DocumentsFeature.cs:17) | Configures local ProseOptions with `./lib/schemas` and registers local ProseMirror singleton |
| [DocService constructor](../../../server/src/Documents/DocService.cs:19) | Injects local wrapper; reads `.Schemas` at lines 68, 78, 184 |
| [DocService wire results](../../../server/src/Documents/DocService.cs:136) | Uses local Prose.DocMaterial and Prose.ICommit |
| [DocHub constructor](../../../server/src/Documents/DocHub.cs:55) | Injects local wrapper and assigns unused field; still triggers DI construction |
| [DocHub wire shape](../../../server/src/Documents/DocHub.cs:20) | Uses local DocMaterial/ICommit |
| [DocCommit](../../../server/src/Documents/Doc.cs:106) | Implements local ICommit |
| [Semantic integration tests](../../../test/src/Integration/SemanticIndexing.test.cs:66) | Resolve local wrapper for schema access at lines 66, 78, 255 |
| [Hub authorization test](../../../test/src/Integration/DocHubAuthorization.test.cs:194) | Constructs local DocMaterial |
| [OpenAPI transformer](../../../server/src/Api/OpenApi/OpenApiTransformers.cs:465) | References `ICommit` by schema-name string, with an existing schema test; not another wrapper invocation |

[The local constructor](../../../prose/Prose.cs:145) requires embedded bundle.js, executes JavaScript at line 155, then loads schemas at line 171. Consequently, merely removing the project reference is insufficient for this checkout. Managed `Node.FromJSON`/`Transform` calls remain in [Doc](../../../server/src/Documents/Doc.cs:47), and [DocService](../../../server/src/Documents/DocService.cs:214) already invokes NuGet `Collab.ApplyCommit` and `ProseJson`. No active app calls were found to the wrapper's MapCommit, Snapshot, Echo or RegisterSchema methods. Their internal use during wrapper construction remains. [Package API evidence](/tmp/stepwise-ci-research-withdrawal-package-api.log), [call-site evidence](/tmp/stepwise-ci-research-withdrawal-call-sites.log).

## Final implementation

[The workflow](../../../.github/workflows/build.yaml) validates PRs (including forks), pushes and manual runs with explicit `contents: read`. Frontend and .NET jobs run independently. The .NET job explicitly prebuilds the currently referenced legacy bundle before its first test build, with a retained prebuild log. UI tests/build/Storybook and Playwright lint/typecheck collect logs; .NET uses `-m:1`, emits TRX, and publishes Release. Failure diagnostics upload with `always()`.

The two stale [semantic tests](../../../test/src/Integration/SemanticIndexing.test.cs) now use relevant queries or controlled strong vectors and assert weak/cross-tenant exclusions. Product default remains `0.55`; existing threshold tests are unchanged. [UI MSBuild](../../../ui/StepWise.Ui.proj) uses frozen pnpm installation.

Release output crosses the artifact boundary as tar. The image job extracts it, builds once with the existing [Dockerfile](../../../Dockerfile), records the immutable image ID, and runs [the smoke script](../../../scripts/ci/smoke-image.sh) by ID using its default CMD. Disposable pgvector smoke covers auth API shape, a nonexistent-user Identity database lookup, migrations, initialization, vector extension, SPA assets and non-root executable startup. Cleanup removes only owned containers, their anonymous volume and network.

Registry credentials and publication are gated to main/version-tag pushes. PR/fork, feature and manual checks use no registry secrets. Publication tags/pushes the recorded tested image ID; no second build occurs.

## Review: P1 pipeline failure propagation

Explicit `defaults.run.shell: bash` applies to every run step. GitHub's [official shell table](https://docs.github.com/en/actions/reference/workflows-and-actions/workflow-syntax#defaultsrunshell) specifies explicit Bash as `bash --noprofile --norc -eo pipefail {0}`. Deliberate upstream exit 23 through tee returned 23 and prevented a continuation; old unspecified-shell flags returned 0. [Experiment log](/tmp/stepwise-ci-research-implementation-pipefail.log). Inline finding resolved.

## Official action compatibility evidence

Read the upstream action READMEs and each selected tag's `action.yml` on October 2, 2026. Current documented versions are [checkout v7](https://github.com/actions/checkout), [setup-node v7](https://github.com/actions/setup-node), [setup-dotnet v6](https://github.com/actions/setup-dotnet), [upload-artifact v7](https://github.com/actions/upload-artifact), [download-artifact v8](https://github.com/actions/download-artifact), [login-action v4](https://github.com/docker/login-action), and [metadata-action v6](https://github.com/docker/metadata-action). They use Node 24; setup/checkout documentation specifies Actions runner >= 2.327.1 (the newer checkout container credential behavior requires >= 2.329.0). The workflow uses GitHub-hosted `ubuntu-latest`.

Upload v7 defaults to ZIP (`archive: true`), supports named artifacts, and download v8 supports that transfer. The tar contents preserve executable permissions even when ZIP extraction makes the outer tar file mode 644. Docker's old build/push action is removed: ordinary `docker build`, smoke, and `docker tag`/`docker push` keep the tested image intact. Local copies of the official documentation are under `/tmp/stepwise-ci-doc-*`.

## Final validation

Validation uses warmed package/container caches but explicitly clears all relevant .NET bin/obj (including the currently referenced local project), legacy dist and UI dist. Reference source remains byte-for-byte unchanged; tracked reference JavaScript build files are preserved.

| Check | Result |
| --- | --- |
| Cold workflow sequence | Frozen pnpm install → solution restore `-m:1` → explicit legacy bundle prebuild → first Debug solution test invocation passed |
| Full solution tests | **222 passed, 3 existing skips**: 82 server, all 136 integration including SignalR authorization/collaboration, 4 core; archived project has no discoverable tests, as before |
| Separate cold Release sequence | Frozen pnpm install → explicit legacy bundle prebuild → first Release publish invocation passed |
| Archive preservation | No source/project diff; our new local test absent; project refs, solution and pnpm membership retained |
| Frontend checks | 35 passed/1 existing skip; UI/Storybook builds passed; Playwright lint passed with 6 existing warnings and typecheck passed |
| Workflow/static checks | actionlint 1.7.12, shell syntax, whitespace and publication predicates passed; reviewed P1 pipefail fix retained |
| Final tar handoff/image smoke | Passed by immutable ID/default CMD; owned resource cleanup verified |
| Hosted Actions/registry publication | Unexecuted; known access failures not retried |

After the latest supervising/user correction, source hashes still match the validated final CI-only snapshot exactly. No further build or smoke repetition was needed. The exact cold Debug commands match the .NET workflow order. No second dotnet build or process-only threshold override was needed. Complete integration coverage exercises the currently registered wrapper and managed schema/document/collaboration paths; service registration alone is not runtime evidence.

Logs: [frozen install](/tmp/stepwise-ci-research-final-pnpm.log), [restore](/tmp/stepwise-ci-research-final-restore.log), [explicit prebuild](/tmp/stepwise-ci-research-final-prebuild.log), [cold full tests](/tmp/stepwise-ci-research-final-tests-cold.log), [TRX](/tmp/stepwise-ci-final-results/), [cold Release prebuild](/tmp/stepwise-ci-research-final-release-prebuild.log), [cold Release publish](/tmp/stepwise-ci-research-final-publish-cold.log). [Publication gates](/tmp/stepwise-ci-research-aligned-workflow-gates.log), [pipefail experiment](/tmp/stepwise-ci-research-implementation-pipefail.log).

The earlier original-wrapper image `stepwise-ci-research:20261002213559` was tar→ZIP→extracted with executable mode 755 and its default-CMD API/database smoke passed again after migration withdrawal. Final tested image: `stepwise-ci-research:20261002221603`, ID `sha256:da33714d1f867cf2b4c118497d22adeb18f6bce3c22539ebe86767c8e275d7eb`. Tar→ZIP→download→tar extraction preserved server mode 755 and directory contents matched. The image ran its default CMD (`/stepwise/StepWise.Server`, no arguments/overrides) by the same immutable ID. Production app/API/database/pgvector checks passed. Its containers, PostgreSQL anonymous volume and network were verified absent after cleanup; unrelated Docker resources were preserved. [Final handoff/build/smoke log](/tmp/stepwise-ci-research-final-image.log), [diagnostics](/tmp/stepwise-ci-research-final-image-smoke/). Re-run with `bash scripts/ci/smoke-image.sh sha256:da33714d1f867cf2b4c118497d22adeb18f6bce3c22539ebe86767c8e275d7eb /tmp/stepwise-ci-research-final-image-review`. Image retained locally, not pushed.

Final comparison by file content and mode found five changed paths: server DLL/PDB, static web asset endpoints metadata, and prose DLL/PDB. Handoff/image smoke was therefore repeated for the final payload and passed. [Comparison log](/tmp/stepwise-ci-research-final-payload-comparison.log).

Previous **223 passed/3 skips** and image `stepwise-ci-research:20261002220622` belong to the withdrawn migration, not the final implementation. Their logs remain historical only.

## Limitations and deferred work

The historical **43 integration failures** were traced to the currently referenced legacy wrapper requiring a bundle absent during first project evaluation. The explicit CI prebuild avoids this resource-ordering defect without rewriting the project. Direct cold dotnet commands without that prebuild retain the original limitation. Dependency removal is deferred; no new local prose tests, source changes or project improvements remain.

Browser E2E is explicitly deferred. Packaged smoke verifies Production auth API, a real Identity database lookup, migrations/initialization/pgvector, SPA assets and non-root executable; it does not claim registration, confirmed-account login, page creation or Prose initialization within the container. Complete Debug integration tests exercise document runtime, including schema/transforms/collaboration. Semantic integration uses CPU TEI; image smoke uses supported keyword-only configuration. The `0.55` default and existing threshold tests are unchanged.

Hosted Actions, actual artifact-service transfer and registry credentials/pushes remain unverified. Known 403/MCP401 failures were not retried. Local caches are warm; tar/ZIP simulation proves permission preservation locally. Existing-database migrations, deployment/TLS and hosting remain outside scope. No commit, push, PR or deployment was performed.

Lessons: [retro.md](retro.md).

## Research snapshot before implementation

The following evidence records the original defects and investigation. Descriptions and recommendations below record the pre-implementation investigation. The current user correction above supersedes the original proposal to repair the archived project; the CI-only prebuild supersedes the earlier proposed project repair.

## Scope and evidence

Investigated commit `f4d27354f0b9c2c3735e7208aac4917af0ec45b0` on October 2, 2026. Reviewed the GitHub workflow, application build graph, container packaging, test fixtures, and existing AWS Copilot manifests. After investigation, the user confirmed AWS Copilot is legacy and requested its removal. Removed its eight tracked configuration files and the associated Copilot/ECR commands and image tag in [server/package.json](../../../server/package.json). Application code and the GitHub workflow were not changed. No images were pushed and no deployments or cloud-resource deletions were performed.

Historical GitHub failures could not be inspected: the available Git credential returned HTTP 403, `Resource not accessible by personal access token`, for both Actions runs and commit check runs. The GitHub MCP connection returned `401 Bad credentials`; the other connector returned no workflow runs for the current commit. Therefore the findings below distinguish local reproductions and repository configuration defects from unverified hosted-run history. Docker Hub credentials, branch protection, and live AWS state remain unverified.

## Current delivery paths

- [GitHub Actions](../../../.github/workflows/build.yaml): every push/manual dispatch → dependencies → Debug .NET tests → UI tests/build → Storybook build → Release server publish → artifact transfer → Docker Hub image build/push. There is no deployment step.
- AWS Copilot was a separate legacy deployment path with a fixed ECR digest and no active application tests. Its repository configuration and associated scripts have now been removed at the user’s request. It is not a candidate for repair.
- [Docker Zoo](../../../docker-zoo/README.md) is a more current local Release deployment example, including PostgreSQL with pgvector, optional semantic inference, and the correct override of the existing Kestrel endpoint.

## Confirmed blockers and defects

### 1. Retired artifact actions prevent the GitHub workflow from succeeding

[The workflow](../../../.github/workflows/build.yaml) uses `actions/upload-artifact@v2` and `actions/download-artifact@v3`. Those versions are retired on GitHub.com. GitHub's [deprecation notice](https://github.blog/changelog/2024-04-16-deprecation-notice-v3-of-the-artifact-actions/) explicitly says using retired versions results in workflow failure.

Replace both sides of the artifact transfer with supported, compatible versions. Also refresh the other old action majors as routine maintenance, without confusing their age with this confirmed retirement defect. The exact job/step where past runs stopped still needs Actions read access.

### 2. A fresh .NET build omits the generated ProseMirror bundle

The first execution of `dotnet test StepWise.sln -m:1 --configuration Debug --no-restore` in this fresh worktree failed **43 of 136 integration tests**, with 93 passing. The server unit tests passed 82 with 3 skipped; core passed 4.

A focused rerun using the same binaries and detailed logging exposed the underlying exception:

```text
System.Exception: Source not found!!
at StepWise.Prose.ProseMirror..ctor(...) in prose/Prose.cs:line 145
```

[The project](../../../prose/prose.csproj) expands `EmbeddedResource Include="dist\**"` during project evaluation, when the generated directory does not yet exist. Its `BuildTypeScript` target generates the bundle only before `CoreCompile`. The initial assembly contained `prose.lib.schema.json` but not `prose.dist.bundle.js`; a second build contained both, with no source changes.

Fix the MSBuild dependency/resource declaration so generation occurs before resource processing and the generated resource is included on the first build. Do not rely on running the build twice or caching the generated directory. Validate from an actually empty generated-output directory, and cover runtime initialization of ProseMirror. Its existing test source is commented out, and the test runner currently reports no tests for that assembly.

### 3. Two integration tests assume search behavior from before the similarity threshold

After rebuilding with the generated bundle present, integration results improved to **134 passed / 2 failed**. A focused rerun reproduced both failures:

- `Search_UsesBestPublishedChunkAndKeepsResultsUniqueAndTenantIsolated`: expects two results but receives one. It deliberately gives the second page the opposite of the query vector, which becomes similarity zero and is now correctly excluded by the configured threshold.
- `DisablePublishReenable_RemovesStaleSemanticContentAndReusesUnchangedVectors`: expects an unrelated unchanged document in the results for “retired”, but receives none.

[The tests](../../../test/src/Integration/SemanticIndexing.test.cs) predate commit `b952a17` (PR #96), which added `Search:MinSemanticSimilarity = 0.55` in [base settings](../../../server/appsettings.json) and filters semantic-only results in [PageSearchService](../../../server/src/Search/PageSearchService.cs). The shared fixture enables semantic search but does not override this threshold.

Both focused tests passed against the same binaries when run with the process-only override `SW_Search__MinSemanticSimilarity=0`. This confirms the threshold mismatch without changing application code or checked-in configuration.

Update the tests to distinguish indexing/tenant isolation from relevance filtering. Prefer controlled vectors or queries for the indexing scenarios, and explicit assertions for the intended threshold behavior. Do not lower the product default merely to make old assertions pass.

### 4. Artifact transfer strips the executable permission required by the image

[The root Dockerfile](../../../Dockerfile) directly executes `/stepwise/StepWise.Server`. The workflow uploads and downloads the publish directory as a ZIP artifact, which [does not preserve file permissions](https://github.com/actions/upload-artifact#permission-loss): files become mode `644`. The Dockerfile copies those files without restoring the executable bit.

Consequently, even after upgrading the actions, the image can build/push successfully and then fail to execute its default command. This is a documented artifact-format consequence combined with the current Dockerfile, not an observed historical container log. Preserve modes with a tar archive, explicitly restore the executable mode, or launch the framework-dependent DLL through `dotnet`. Add an image startup check after the actual artifact handoff.

## Delivery and coverage gaps

### GitHub validation and publication

- There is no `pull_request` trigger. Branch pushes run checks, but fork PRs and the proposed merge result are not explicitly covered.
- The publication condition is `github.event_name != 'pull_request'`, while the only configured events are push and manual dispatch. Every successful branch push therefore attempts Docker Hub login and publication. Decide which branches/tags should publish, and identify images by commit SHA/digest for subsequent promotion.
- Test failures prevent all later checks in the single sequential build job from running. Independent .NET and frontend jobs would make failures easier to diagnose; the publish job should require their success.
- Playwright tests, lint, and TypeScript checks are absent from CI. Static checks already run without an app stack. Browser tests require Chromium plus an isolated running app and endpoint discovery, as described in the [suite README](../../../StepWise.Playwright/README.md). One document-publication journey remains explicitly quarantined with `test.fixme`; adding the suite will not cover that scenario until its underlying editor issue is resolved.
- The .NET integration fixtures already create isolated PostgreSQL/pgvector and CPU TEI containers through Aspire. Do not add a duplicate shared database or assume the suite is unit-only. Hosted-runner Docker access, cold image/model downloads, readiness time, and CPU inference duration need validation. Local caches can hide first-run costs.
- No test-result/diagnostic artifacts are collected on failure. Add structured .NET results and browser traces when browser tests are enabled. No packaged-image smoke check exists.
- Storybook is built but not uploaded or deployed; decide whether its build is a required product gate or an independent UI validation job.
- Caching and cancellation of superseded runs are secondary improvements after correctness. The UI and prose MSBuild targets also invoke package installation, despite the initial frozen workspace install.

### Deployment decisions remaining after legacy removal

- GitHub currently stops at Docker Hub publication. Choose a future deployment target separately; rebuilding the legacy Copilot path is out of scope.
- [Production settings](../../../server/appsettings.Production.json) define `https://localhost:5000`. A deployment needs an explicit endpoint/TLS configuration; the [current Compose example](../../../docker-zoo/docker-compose.yml) overrides the existing endpoint to listen over HTTP on all interfaces.
- PostgreSQL must include pgvector even with semantic search disabled. Semantic mode additionally needs the supported TEI/model endpoint; keyword-only operation is supported without it.
- Current source contains one regenerated [initial migration](../../../server/src/Data/Migrations/20261001154421_Initial.cs). The [knowledge-base work record](../2026-09-30-knowledge-base-pages/README.md) explicitly targeted a fresh database and replaced the previous migration chain. Any future deployment onto an existing database needs an explicit compatibility/data decision.
- Production health endpoints are not mapped by [ServiceDefaults](../../../StepWise.ServiceDefaults/Extensions.cs). Define meaningful readiness for an eventual deployment or image smoke test; serving the SPA alone does not verify application/database readiness.

## Local validation

Environment: Linux x64, .NET SDK 10.0.401, Node 24.21.0, pnpm 8.15.4. Existing package/container/model caches were available; this was a fresh worktree, not a fresh hosted runner.

| Check | Result |
| --- | --- |
| Frozen pnpm install | Passed |
| Solution restore, `-m:1` | Passed |
| First Debug solution test run | Failed: integration 93 passed / 43 failed; server 82 passed / 3 skipped; core 4 passed |
| Focused integration test, same binaries | Failed with missing embedded ProseMirror source |
| Second Debug solution test run | Failed: integration 134 passed / 2 failed; server 82 passed / 3 skipped; core 4 passed |
| Focused semantic tests with default settings | Both failures reproduced |
| Same two tests with process-only similarity threshold zero | Both passed; no source/configuration edits |
| UI unit tests | 35 passed / 1 skipped |
| Production UI build | Passed; bundle-size and sourcemap warnings |
| Storybook build | Passed; warnings |
| Playwright lint | Passed; 6 warnings |
| Playwright TypeScript check | Passed |
| Release server publish, `-m:1` | Passed after the preceding builds; publish output contains the server executable and SPA |
| Legacy removal | JSON parse and diff whitespace checks passed; no remaining active references to the old Copilot deployment/ECR account |

Browser journeys, GitHub artifact transfer, image push, and production deployment were not run. Existing prior [Docker runtime validation](../2026-09-30-ubuntu26-docker/README.md) used a probe payload and does not substitute for testing the real application after GitHub artifact transfer.

## Recommended implementation order

1. Repair the fresh-build generated-resource defect and update the two stale semantic-test expectations; prove the first build passes. Upgrade artifact actions and preserve executable permissions. Run the hosted pipeline with Actions/check read access and collect failure diagnostics.
2. Establish PR validation and a tested Release image: .NET and frontend checks, inexpensive Playwright static checks, image startup verification, and intentional publication rules. Add browser journeys with their explicit app lifecycle.
3. Agree on the delivery destination and promote the exact tested image digest. If the initial goal is image publication only, keep hosting/deployment work separate. The legacy Copilot path has been removed, as requested.

## Questions for discussion

- Is the first milestone a tested published image, a staging deployment, or production deployment?
- If deployment is included, what hosting target should replace the legacy Copilot path?
- Should image publication continue using Docker Hub?
- Can the GitHub connection provide read access to Actions and Checks so the local findings can be correlated with actual failed runs?
