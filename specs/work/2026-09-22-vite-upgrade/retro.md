# Vite upgrade notes

- Standard decorators are required for the existing MobX accessor stores. The React SWC plugin's configuration hook replaces the old package patch and also activates SWC for production builds.
- Storybook 10 evaluates its configuration as ESM: local imports need explicit extensions. Explicit `react-docgen-typescript` retains the configured prop filtering and handles the app's TypeScript syntax.
- Keep Node and pnpm requirements aligned between development documentation, package metadata, and CI.

- Storybook 10 prioritizes an explicit CLI port over `SBCONFIG_PORT`. Omit `-p 6006` from the shared script so isolated Aspire instances receive the correct port; the standalone default is already 6006.
- Follow-up: correct the Dialog story's React Aria heading slot and check related dialog stories. That markup and React Aria dependency were unchanged by this migration.
- Browser tooling initially failed to open the integrated browser. Temporary Playwright tooling and extracted runtime libraries outside the repository enabled the headless checks without adding application dependencies.

- A browser `pageerror` listener alone misses Storybook module-loading failures. Inspect error panels and console errors as well as the rendered preview.
- Storybook 10 rejects implicit action callbacks invoked during rendering. Use explicit `fn()` args where components emit callbacks during initialization, as Stacked Tabs does.
- Complete preview screenshots exposed additional existing story fixture gaps (empty routers, missing workspace context, missing chart options). Keep those distinguishable from migration regressions.

- React Aria Modal chooses trigger context only when neither `isOpen` nor `defaultOpen` is supplied. Wrapper defaults can unintentionally turn an uncontrolled trigger-based overlay into a controlled closed overlay.
- Use real Playwright clicks for pointer behavior; the older React Aria version's hit testing did not respond to Testing Library's synthetic pointer clicks in the browser. The committed Storybook interaction check uses keyboard activation, while Playwright covers the mouse path.
