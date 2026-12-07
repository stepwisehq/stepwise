# Planning notes

- Check current dependency manifests before treating a draft's version constraints as current: Tiptap was already upgraded.
- Inspect dependency behavior before designing optimizations. prosemirror-highlight already owns unchanged-block decoration caching and async-load refresh; another cache is unnecessary.
- Separate proposed cuts from accepted decisions. The user explicitly accepted tabs and the curated language set before implementation.
- Validate actual bundling: importing the full Shiki language registry emitted unrelated grammar chunks. A small curated alias table retained the intended bounded dependency surface.
- Validate actual theme ownership: Editor stories have a RootStore, which the theme hook prefers to the global Storybook ThemeCtx. Synchronize the story store instead of changing production theme ownership.
- Playwright `fill()` on nested code node-view DOM did not model multiline code editing correctly. Real editor focus/selection and clipboard paste protect the intended user behavior. SVG text can concatenate separate word tspans, so assertions must tolerate omitted inter-word whitespace.
- Keep Mermaid staging attached until queued rendering settles, even if its originating view unmounts; ignore obsolete output and remove staging in finally.
- Independent review caught inherited object properties in alias lookup. Unknown language fallback must check own keys in both grammar and alias maps.
