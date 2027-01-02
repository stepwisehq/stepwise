# React Settings retrospective

- Check the path into a modal, not only its responsive layout. On narrow screens the original account trigger could sit outside the viewport even when the dialog itself fit.
- A consent fetch cannot deliver the OAuth callback. Preserve browser navigation for decisions and for resuming login or denial when eligibility changes during the handoff.
- Preserve eager organization loading. Starting it on workspace mount puts the organization menu behind the default workspace lookup on the home route.
- Account-level reads can use the generated client without depending on the ambient organization. Keep the OpenAPI contract available even on installations where the feature is off.
