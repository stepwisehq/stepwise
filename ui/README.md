# StepWise UI

The StepWise UI is a React 18 application built with Vite, React Aria Components, MobX, React Router, Tailwind CSS 4, and Tailwind Variants.

## Development

Install dependencies from the repository root and use the UI scripts:

```sh
pnpm install --frozen-lockfile
pnpm --dir ui dev
pnpm --dir ui test:run
pnpm --dir ui build
pnpm --dir ui storybook
pnpm --dir ui build-storybook --disable-telemetry
```

Use the repository Aspire AppHost when the UI needs the server, authentication, or other distributed resources.

## Component conventions

React Aria Components own accessible interaction behavior, transient control state, keyboard navigation, selection, and overlay focus management. MobX stores continue to own application data and business rules.

Thin StepWise wrappers may add product defaults, but they preserve the public React Aria prop contract:

- Forward React 18 refs.
- Keep native `style`, static or function `className`, and function children.
- Apply wrapper classes with `composeRenderProps`, spreading other props first.
- Use `appearance` for a visual axis instead of shadowing the native `style` prop.
- Keep behavior slots such as `drag`, `remove`, and `chevron` intact.

Use Tailwind Variants for controls with real design axes or multipart recipes. Use plain Tailwind classes for simple layout. The shared semantic colors are `surface`, `surface-muted`, `content`, `content-muted`, `control-border`, `accent`, `danger`, and `focus`. User-selected light and dark themes remain class driven.

Compound controls use React Aria `Provider`, component contexts, and typed slot values. Text uses `TextContext`; Tabler icons use the local `IconContext`. Tailwind Variants slots compute classes and are separate from React Aria behavior/context slots.

## Intentional hook and CSS usage

Hooks remain appropriate where no component owns the interaction:

- editor DOM integrations and image/panel resize handles use React Aria hooks;
- ECharts keeps Spectrum's resize observer utility because the chart canvas needs container measurements;
- asynchronous collection data stays on `useAsyncList` or `useListData`.

Keep CSS for editor/prose content, animations, forced-colors rules, and structural selectors. A separately imported stylesheet that uses `@apply` must `@reference` the global theme in `src/main.css`.
