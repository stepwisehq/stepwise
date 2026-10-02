# Retro

## Lessons

- User feedback preferred one existing search service owning indexing and querying.
  An extra embedding-only wrapper reduced constructor parameters but did not create
  a useful product boundary; moving search work out of RunbookService was simpler.
- Complete a feature boundary with its namespace, tests and registration together.
  Search owns both indexing and retrieval; Runbooks decides when to invoke them.
- Put deployment defaults in base/Development app settings. Build switches and shared
  source linking were unnecessary for environment configuration.
- Test startup behavior and publication/search outcomes rather than enumerating all
  DI registrations. A service-resolution test does not verify API-key transmission.
- Disabling inference must invalidate vectors on content publication, rather than
  merely skip their regeneration. Metadata updates can preserve unchanged vectors.
- Adding a prefixed environment provider after the default configuration pipeline
  changes precedence. Re-applying command-line configuration restores the normal
  order and lets WebApplicationFactory's explicit startup settings beat ambient flags.
- Npgsql hides passwords after opening a connection. A second test factory must use
  the fixture's original connection string rather than recover it from an opened DbContext.
- Compose boot needs to override the Kestrel endpoint already present in appsettings;
  adding a separate HTTP endpoint leaves the HTTPS certificate requirement in place.
- Rendered Compose configuration contains explicit network/volume names. Validation
  copies must remove those names to retain project isolation. Fresh databases and a
  fresh model cache exposed the readiness/download behavior directly.
- Keep builds/restores sequential when they share intermediate directories across
  configurations. A first overlapping Debug/Release attempt rewrote restore assets;
  sequential final build/publish checks passed.

## Follow-ups

- Revisit real-model CI resource usage only after measuring it; coverage remains intact.
- If users later need immediate semantic coverage after enabling, design an explicit
  backfill separately. This MVP regenerates missing vectors on the next publication.
