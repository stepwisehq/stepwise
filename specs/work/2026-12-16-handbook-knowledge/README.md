# Handbook: Knowledge

Started: 2026-12-16 · Status: Complete

## Scope and delivery

1. Link **Start here** to [Knowledge](../../../docs/knowledge/README.md) with two child guides: [Organize pages](../../../docs/knowledge/organize-pages.md) and [Runbooks](../../../docs/knowledge/runbooks.md). Pair each gesture with its drop cue. Explain how to turn an instruction into a workflow step.
2. Record the real page tree with Playwright's pointer visible. After feedback, replace the three-page example with an expanded eight-page tree and a continuous drag preview. Keep the approved [recordings](../../../docs/knowledge/media/) beside the guide, not in the UI's public directory.
3. Package the GIFs alongside the Handbook Markdown. On first import, the [provisioner](../../../StepWise.Server/src/Pages/DocumentationInitialization.cs) saves each packaged GIF through the file service in the existing transaction. It uses a container per workspace so a new import doesn't conflict with an archived Handbook. Each referencing document gets a native attachment and its image nodes use file IDs, just like editor uploads.

Existing editable snapshots remain untouched. No migrations, refresh mechanism, new public routes, editor changes or drag-and-drop changes.

## Verification

- Checked the insertion line, group outline and actual tree order. **Handovers** moved from level 1 to 2 and back, with **Morning shift** and **Evening shift** moving from level 2 to 3 and back.
- In a local GitHub-flavored Markdown preview, both relative images decoded. In Chromium on a fresh isolated import, verified hierarchy, navigation, alt text and multiple distinct frames per GIF. Authenticated downloads matched the original bytes. Anonymous requests returned 401.
- Passed 43 Markdown import/parser tests and 14 hosted documentation and file authorization tests, including rollback and reimport.
- Release publish contained the Markdown and GIFs under Handbook resources, with no public Handbook directory. The browser publishing and execution test passed during the initial guide work.

## Review

Independent correctness, quality and architecture reviews covered the integrated native attachment implementation. After review, narrowed the hosted attachment check to both GIFs on the intended publication and excluded images nested in alt text from attachment tracking. A focused architecture recheck found no further issues.
