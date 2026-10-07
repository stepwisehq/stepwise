# Notes

Inference connection and model IDs belong to the application. Provider model IDs
remain inside model definitions; assistant selection must not embed a provider ID.

Explicit AppHost local hosting avoids starting a GPU container when selecting a
remote provider and leaves hosting independent of any consumer feature.

`IOptions` preserves restart-only behavior even when JSON change detection is
enabled. Configuration clients and request-scoped assistant tools have separate
DI ownership.

Follow-ups: configured model listing/picker, organization/workspace defaults and
access policies, then managed connections. Revisit retained conversations when
selection/access becomes workspace-scoped.

Hosting tests should supply their own content root and environment when an AppHost
loads developer local settings. Override those through Aspire's testing-builder
hook so forwarding assertions can stay strict without reading private settings.
