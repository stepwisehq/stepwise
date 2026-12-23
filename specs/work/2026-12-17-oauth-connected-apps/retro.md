# OAuth and connected apps retrospective

## What mattered

- Keep the login change easy to review. Preserving a safe local return did not require restructuring Google's account-linking and lockout paths. The narrower change made it easier to verify what stayed the same.
- Separate the connection from each device's credentials. One permanent grant makes disconnect apply to every device, while rotating tokens let an idle device expire independently. That distinction also explains why retrying a spent token can disconnect sibling devices.
- Test the client with scopes omitted as well as explicitly configured. Codex CLI 0.162.1 treated advertised scopes as requests. A successful login alone would not have caught the loss of the access-only default.
- Restart after two successive access expiries. One successful renewal proves the initial refresh token worked; the second proves the CLI saved its replacement. Use a controlled clock for the 30-day boundary.

## Follow-ups

- When upgrading the CLI, recheck scope negotiation, simultaneous processes and persistence across restarts. The MVP verified isolated file-backed profiles, not OS keyring storage.
- Keep required SSO and multi-tenant login routing with Identity ([#14](https://github.com/stepwisehq/stepwise/issues/14), [#15](https://github.com/stepwisehq/stepwise/issues/15)). Neither was required for the single-organization pilot.
