# Retrospective

## What worked

A shared checked-in schema fixture made the .NET export and frontend AJV/browser contract agree without maintaining separate expectations. The plugin registry now stores native JSON nodes while the existing controller serialization keeps the API response unchanged, including the optional-schema serialization behavior.

Capturing the upstream default field through the public registry and wrapping it replaced all dependency patch entrypoints. Normalizing annotations through RJSF's own UI-option reader makes explicit overrides work across both `ui:name` and `ui:options.name`, including root submit-button annotations.

Using the installed v6 types clarified the new array/button and dictionary callbacks. React Aria uses real click events for typed RJSF icon callbacks and direct event-optional callbacks for array removal, eliminating fabricated `preventDefault` methods.

## Lessons

- Native exporter options need explicit serializer metadata and become frozen. Required members and nullable annotations express separate contracts; do not silently turn schema migration into runtime input validation changes.
- Repeated nested object types inside collections can produce references into earlier inline schemas. Rebase schema locations after cloning; never treat arbitrary default/example payloads as schemas. Keep escaped JSON-pointer segments intact.
- Default reconciliation can emit change events without an ID. Comparing against RJSF's computed defaults avoids falsely marking initialization dirty while allowing structural edits. The framework's `arrayMinItems.populate: requiredOnly` keeps optional arrays absent until edited.
- Header-name and header-value controls may share placeholders. Browser tests should select their semantic accessible names, rather than indexing placeholder matches.
- Playwright invocations share a result directory. Run browser suites sequentially; overlapping runs delete each other's trace artifacts.
- A Release restore changes the same project's assets used by Debug. Run a restoring `dotnet test` after changing configuration; `--no-restore` can silently discover no tests when test dependencies were excluded.

## Suggested follow-ups

Review authentication's global 401 policy separately: invalid password submission causes logout/navigation, clearing the local login error. Keep schema dialect support constrained until a real task type needs features outside the current common subset.

## Review

Independent parent review completed on 2026-10-02 with no actionable findings. The reviewer checked all modified/new source, tests/stories, dependency changes, and work records against the approved plan, without editing source.

The reviewer independently reran 10 backend schema tests, 21 frontend SchemaForm/util tests, and the 8-test static Storybook browser suite; all passed. An additional Playwright scenario verified that header name `X.Trace/a~b` and multiple values survive save/reopen. Removed dependency/patch API checks and CRLF-aware diff whitespace checks also passed.

The additional header scenario strengthened coverage of special characters in dictionary keys. Browser evidence covers component/store interactions and the recorded live API smoke; it does not establish remote HTTP workflow execution. No implementation follow-up was required, and no commit, push, or pull request was created.
