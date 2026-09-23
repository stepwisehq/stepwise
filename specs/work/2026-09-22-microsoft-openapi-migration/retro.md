# Microsoft OpenAPI migration retrospective

## What worked

- Capturing the live Swashbuckle document and regenerating the AutoRest client before changing dependencies established a trustworthy zero-drift baseline.
- Comparing parsed documents rather than formatted JSON isolated two harmless writer/metadata differences while proving that paths, operations, parameters, bodies, responses, and schemas stayed intact.
- Using the official API-versioning OpenAPI integration preserved document discovery and routing without building a second service provider or a custom version-document registry.
- Sharing MVC and HTTP JSON converter configuration kept runtime enum serialization and Microsoft schema generation aligned.
- Focused integration assertions around shared references, uploads, representative difficult schemas, and the legacy alias caught compatibility issues without making tests depend on complete JSON formatting.

## Lessons

- Microsoft document transformers can run before later framework processing. A final transformer registered through post-configuration was needed for compatibility normalization that depends on the complete schema graph.
- Microsoft.OpenApi 2.x represents references and nullable schemas differently from the older Swashbuckle-facing API. Compatibility work is clearer when it normalizes the final graph instead of emulating old filters one-for-one.
- AutoRest treats a header's requiredness as a public TypeScript signature decision: changing an optional header to required moves it out of the options object and into every affected method's positional arguments.
- A full semantic document diff plus a generated-client diff is necessary. Either one alone can miss consumer-impacting changes or overstate harmless ordering changes.
- A globally documented header can encode a system invariant rather than endpoint-local implementation needs. Repository history showed that organization middleware, the global parameter, client injection, and selected-organization synchronization were introduced together to carry one ambient tenant context on every generated request.

## Follow-ups

- Resolve the individual contract-review queue one item at a time. Keep preserved behavior until its evidence is reviewed and explicitly approved.
- Fix the pre-existing `FileCreateHandler` requirement-type mismatch in separately scoped authorization work, then repeat the authenticated upload smoke test.
- Plan the client generator's future independently: AutoRest now reports that it is retired, but replacing it was explicitly outside this migration's scope.
