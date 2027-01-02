# Docker zoo OpenRouter default

## Scope and status

Complete: implementation, validation, and independent reviews passed.

Use the latest DeepSeek V4.1 Flash for the OpenRouter Docker zoo example, leaving
local Qwen development/testing and other examples unchanged. Preserve the model
override and existing key-driven assistant enablement.

## Changes

- Set the template and Compose fallback to `deepseek/deepseek-v4.1-flash-1214`.
- Use the model-neutral `openrouter-chat` configuration key and `OpenRouter chat`
  display name so user-selected overrides are not mislabeled.
- Document the default and updating or clearing an existing copied `.env` override.

## Evidence

The [OpenRouter public model catalog](https://openrouter.ai/api/v1/models), checked
2027-01-01, lists `deepseek/deepseek-v4.1-flash-1214` with canonical slug
`deepseek/deepseek-v4.1-flash-20261214`, Chat Completions, and tool support. The
unversioned V4.1 Flash entry still identifies the older September 10 release.
No inference-client changes are needed for the advertised API capabilities.

## Validation

Passed `docker compose config --format json` with temporary environment files and
isolated relevant shell overrides for all six scenarios:

- No copied template: assistant disabled and default model selected.
- Template with blank key: assistant disabled and placeholder connection key retained.
- Template with dummy key: assistant enabled with the configured connection key.
- Blank model: Compose fallback selected.
- Explicit model override: override selected with neutral naming preserved.
- Dummy key with explicit assistant disablement: assistant remains disabled.

All scenarios also checked the default model key, model connection, display name,
and absence of stale Qwen configuration keys. `git diff --check` passed.
No containers were started, live inference requested, or permanent tests added.

## Review

Independent correctness, quality/simplicity, and architecture reviews completed
with no required changes. The explicit template default is retained for visibility
and consistency with the Compose fallback.

## Follow-up: demo discovery

Implementation, validation, and all three independent follow-up reviews complete
with no findings. Recommend
OpenRouter prominently in the repository README and Zoo overview, list it first,
and use it in the Zoo quickstart. Explain no build/GPU, first-run embedding model
download, optional hosted Assistant key, and the no-download alternative.
Demo guidance is docs-only through the root and Zoo READMEs. The added agent
guidance section was removed after reviews at the user's request to keep AGENTS.md
unchanged. No runtime or Compose changes.

Both OpenRouter quickstarts preserve existing `.env` files and identify where to
set the optional key before startup. Temporary-copy checks passed for template
creation, preserving existing settings, and rendering a dummy key with Compose.
Local links/anchors in all four changed guidance files and whitespace checks passed.
No containers started.
