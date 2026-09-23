# Lessons

Aspire's PostgreSQL data-volume helper infers the PostgreSQL major version from
the image tag. A pgvector tag starts with the extension version instead. For the
pinned PostgreSQL 18 image, explicitly mounting `/var/lib/postgresql` avoids that
incorrect inference while retaining the existing generated volume name.

The earlier isolated startup and integration checks used tmpfs, so they never
exercised the persistent volume branch. The added AppHost model regression test
covers that branch without touching the developer's database.

For future database image changes, validate both storage modes and inspect the
existing cluster's version before proposing an upgrade or deleting storage.
