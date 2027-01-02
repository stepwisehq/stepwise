# StepWise UI

The StepWise UI is a React 18 application built with Vite, React Aria Components, MobX, TanStack Router, TanStack Query, Tailwind CSS 4, and Tailwind Variants.

## Development

Install dependencies from the repository root and use the UI scripts:

```sh
pnpm install --frozen-lockfile
pnpm --dir StepWise.UI dev
pnpm --dir StepWise.UI test:run
pnpm --dir StepWise.UI build
pnpm --dir StepWise.UI storybook
pnpm --dir StepWise.UI build-storybook --disable-telemetry
```

Use the repository Aspire AppHost when the UI needs the server, authentication, or other distributed resources.

## Editor schema

The editor and schema generation share [documentExtensions](src/editor/extensions/documentExtensions.ts), including the conditional runbook nodes. After changing extensions, run `pnpm --dir StepWise.UI schema:generate` to regenerate the complete [server schema](../StepWise.Server/lib/schemas/v0.json). The UI test suite checks schema parity in [documentExtensions.spec.ts](src/editor/extensions/documentExtensions.spec.ts).

## Routing

The typed, code-based route tree lives in [routes.ts](src/routes.ts). Use TanStack Router navigation objects with `to`, `params`, and `search` for known destinations. Stores receive the router’s typed `navigate` method; Storybook uses an isolated memory history. Route components read their committed match and validated search through TanStack hooks. Restoring an execution updates store state; opening one through a user action also navigates.

Import shared route paths from [routePaths.ts](src/routePaths.ts) and history classification from [historyNavigation.ts](src/historyNavigation.ts). Keep runtime imports of router construction out of stores and screens: its screen imports would create cycles that can replace store classes during hot reload while the mounted registry still uses their original identities. Type-only router imports are safe because they are erased during compilation.

## API client

[StepWiseClient](src/client/StepWiseClient.ts) inherits flat named methods from the Hey API SDK and owns its Fetch transport. Each instance reads `xSwOrgId` at dispatch, sends cookies, returns `{data, request, response}`, and throws a normalized `ClientError` on failure. Stores extract `.data`. Schema-declared response dates become `Date` objects; document/input/response JSON stays opaque.

```ts
const sw = new StepWiseClient(location.origin)
sw.xSwOrgId = selectedOrgId
const {data: page} = await sw.pageGet({orgId, pageId})
await sw.authLogin({authLoginDto: {userName, password}})
await sw.docAttachmentCreate({
  orgId, docId, body: file,
  'Content-Type': file.type || 'application/octet-stream',
  'x-sw-filename': file.name,
}, sw.uploadOptions({signal, onUploadProgress}))
```

[Connected apps](src/screens/settings/ConnectedApps.tsx) and [consent](src/screens/auth/Consent.tsx) use TanStack Query with this same generated client. Both reads include antiforgery data, so inactive queries are discarded and the cache is cleared on login and logout. Consent is a snapshot of a specific authorization request: do not refresh it on window focus or submit a decision through the Fetch client.

All four binary operations use the shared XHR adapter beneath generated response/error processing. Uploads send raw bytes; the browser supplies Content-Length. Callbacks and signals belong to each request.

Hey API is pinned to `0.99.0`. The real server contract is checked in as [openapi.json](openapi.json); [generation configuration](openapi-ts.config.ts) projects shared version/ambient headers and browser-managed length out of caller arguments. Version and output location live in [shared API configuration](scripts/api-config.mjs). Keep generated files under [src/client/gen](src/client/gen) generated rather than editing them.

Discover the **server** origin with Aspire, then capture explicitly:

```sh
aspire describe --apphost StepWise.AppHost/StepWise.AppHost.csproj --format Json --non-interactive
pnpm --dir StepWise.UI api:capture <server-origin>
pnpm --dir StepWise.UI api:generate
pnpm --dir StepWise.UI api:check
```

Capture contacts `/swagger/1/swagger.json`. Generation and the full-tree drift check use only the checked-in snapshot, so frontend CI needs no server. Capture sorts JSON object keys without changing arrays or schemas. For local HTTPS, supply Node's `NODE_EXTRA_CA_CERTS` with the trusted PEM exported by .NET/Aspire. If a local proxy listens only on IPv4, set `NODE_OPTIONS=--dns-result-order=ipv4first`.

Only the authorized `/f/{orgId}/{fileId}` download action is excluded from OpenAPI. Its route still serves editor and upload download URLs.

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

## Design tokens

[theme.css](src/theme.css) owns reusable design values and the light/dark color contract. It follows [Spectrum’s token tiers](https://spectrum.adobe.com/page/design-tokens): primitive values feed semantic roles; component-specific roles exist only for intentional differences such as the page tree selection palette and authentication illustration.

Use semantic utilities (`bg-surface`, `text-content`, `border-control-border`) and matching CSS variables (`var(--color-surface)`). The `@theme inline` aliases resolve ordinary `--sw-color-*` variables at their point of use, so `.dark` changes mode without repeating color pairs in components. [ThemeStore](src/stores/Theme.ts) owns system and user preference; CSS owns the resulting values. Keep raw palette references inside the theme unless the value is user data or belongs to an external renderer.

Keep layout constraints local. Promote repeated design choices, not every number, into the theme. Use the existing compact `text-xs` through `text-6xl` scale, `rounded-control`/`rounded-overlay`, and named shadows (`center`, `overlay`, `popover`, `assistant-panel`). Motion tokens preserve the existing fast, normal, control, and overlay timings. Font sizes intentionally inherit line-height; changing that is a design change.

Name new component tokens consumed directly by CSS from context to property, such as
`--sw-panel-corner-radius`, `--sw-panel-border-color`, and `--sw-shell-panel-gap`.
Declare these ordinary custom properties in `:root`, with mode overrides in `.dark`
when needed. Keep units in values. Tailwind theme namespaces such as `--radius-*`
and `--color-*` retain their required category-first names for generated utilities.

Use `accent`, `positive`, and `danger` for foreground emphasis. Filled controls use paired roles such as `bg-accent-fill text-accent-fill-on`; a foreground accent that becomes lighter in dark mode is not a suitable background for white text. Keep intentional logo, authentication, workflow-category, and page-tree differences in their named roles.

Keep forced-colors rules in the owning component. Inline theme utilities resolve through `--sw-color-*`, so overriding only `--color-*` does not override a generated utility. Prefer browser system color adjustment for ordinary controls; use explicit system colors for custom indicators and focus outlines. Third-party chart/editor themes and embedded brand artwork retain their own color systems.

[main.css](src/main.css) imports Tailwind v4, the theme, [document typography](src/editor/typography.css), and the React Aria and typography plugins. The `prose-doc` utility customizes the typography plugin’s defaults for documents and runbook steps. Separate component stylesheets use `@reference` to this entry point. Add light and dark values together and review both modes, including hover, pressed, selected, disabled, invalid, and keyboard focus states, before changing a shared role.

Positive content in light mode and positive fills use green700 to keep text readable: white on green700 has approximately 4.94:1 contrast, compared with 3.22:1 on green600. This intentional contrast correction applies to success badges and CTA buttons.
