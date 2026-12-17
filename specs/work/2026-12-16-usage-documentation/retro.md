# Usage documentation retrospective

## What mattered

- Selecting files at build time keeps the importer independent of the audience. A README can give a section a useful introduction without forcing every source directory into the sidebar.
- A sibling link such as `./<page-id>` worked from the normal page URL but not when the browser opened the same page with a trailing slash. Moving initialization below endpoint mapping still left the named route unavailable to the link generator during first-run provisioning. The [page feature](../../../StepWise.Server/src/Pages/PagesFeature.cs) now owns the startup path alongside the route, and a [hosted check](../../../StepWise.Server.Tests/src/Integration/PageLinks.test.cs) compares the two. No routing or editor behavior changed.
- An existing development workspace skips only its own import. Triggering a real database failure during handbook indexing demonstrated that a failed two-collection import leaves neither completion marker.
- The collaboration initializer replaces content, not root attributes. Setting attributes on that same transaction preserves the incoming snapshot without sending local edits. A text-only peer edit is a stronger preservation check than replaying an explicit hash update.

## Follow-ups

- Consider same-tab navigation for internal StepWise page links in read mode. Keep external links, modified clicks, middle-clicks and editing behavior unchanged. Deferred from this MVP.
- Existing workspaces are editable snapshots, not mirrors. Changes to bundled content or the UI path prefix do not rewrite stored links. Decide how to preserve local edits before introducing a refresh mechanism.
- Use a fresh isolated database for end-to-end authoring checks. When the handbook grows, revisit manual ordering or media support based on actual guides.
