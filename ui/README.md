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

All four binary operations use the shared XHR adapter beneath generated response/error processing. Uploads send raw bytes; the browser supplies Content-Length. Callbacks and signals belong to each request.

Hey API is pinned to `0.99.0`. The real server contract is checked in as [openapi.json](openapi.json); [generation configuration](openapi-ts.config.ts) projects shared version/ambient headers and browser-managed length out of caller arguments. Version and output location live in [shared API configuration](scripts/api-config.mjs). Keep generated files under [src/client/gen](src/client/gen) generated rather than editing them.

Discover the **server** origin with Aspire, then capture explicitly:

```sh
aspire describe --apphost StepWise.AppHost/StepWise.AppHost.csproj --format Json --non-interactive
pnpm --dir ui api:capture <server-origin>
pnpm --dir ui api:generate
pnpm --dir ui api:check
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
