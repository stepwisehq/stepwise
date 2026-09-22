# Retrospective

Storybook already supports `SBCONFIG_PORT`, so Aspire integration requires no launcher script or worktree port registry. Use the generic JavaScript resource because Storybook owns its Vite server.

The shared browser tab was hidden with an initial zero-sized viewport. A defined viewport and Playwright clock advancement allowed the standalone manager to render. Direct story URLs reliably rendered through Aspire; native mouse interactions in the hidden tab were unreliable, while dispatching a click exercised the tab's selection behavior. A blank hidden manager alone is not evidence of an application failure.

The first cold preview briefly reported invalid React hook calls while Vite reoptimized dependencies and reloaded; subsequent previews rendered. No dependency upgrade or React configuration change was needed for this smoke check.

Follow-up: consider updating the older Storybook dependencies separately and running a broader story audit. The existing warnings about absent MDX files and the local ProseMirror package remain outside this integration's scope.

Connected-story verification must include an authenticated network request. The
Storybook 7 Vite builder replaces `server` configuration after loading the app's
Vite config, so shared proxy settings must be restored in `viteFinal`. Use Aspire
service references and the existing development login endpoint instead of fixed
ports and ignored JWT files. Component rendering alone did not verify this path.
