# Unified operation context

Started: 2026-09-29  
Status: Proposed; not started

## Brief

Explore replacing separately injected request-scoped actor, organization, and future execution contexts with one canonical operation context that can represent HTTP requests, SignalR invocations, background jobs, and other application entry points.

The context would describe who is acting, which organization was explicitly selected for the operation, and where the operation originated. It would carry context, not grant authority: persisted resources remain the source of truth for ownership, and authorization still compares the actor to the actual resource.

This idea arose during the resource-authorization work while reviewing the existing scoped `ClaimsPrincipal` registration and `OrgAccessor`. It is deliberately separate from that work; do not introduce this refactor while completing the authorization fixes.

## Design direction

A possible core shape is an immutable scoped value such as:

```csharp
public record OperationContext(
    ClaimsPrincipal? Actor,
    OrganizationSelection? Organization,
    OperationSource Source);

public record OrganizationSelection(
    int Id,
    OrganizationSelectionSource Source);
```

Names and fields are illustrative rather than decided.

Compose the canonical context at application entry points:

- HTTP: authenticated principal plus the endpoint's route- or header-selected organization.
- SignalR: connection principal plus the resource scope selected by the invocation or connection.
- Background jobs: an explicit system actor plus the persisted job organization, or no single organization for trusted cross-organization work.
- Other hosts: construct the same context explicitly for their operation scope.

Expose focused projections when useful, for example `ICurrentActor` or `ISelectedOrganization`, backed by the same canonical context rather than separately mutable state. Services should depend only on the projection they need.

## Required boundaries

- The context is descriptive; it is not proof of organization membership or resource ownership.
- Route IDs, headers, and context selections remain selectors. Authorization must still load and evaluate the persisted resource.
- Explicit organization routes remain authoritative for their endpoint. A generic factory must not silently choose header scope over route scope.
- Do not introduce ambient EF tenant filters. Trusted jobs and cross-organization processing must continue to work.
- Do not force the context into every domain service. Use it in application/orchestration services that genuinely need actor or selected-scope information; keep resource ownership and important relationships explicit deeper in the domain.
- Avoid a mutable service-locator-style property bag. Prefer a small typed model with explicit construction and derivation.
- Preserve the existing organization-claim authorization model unless a separate work item changes it.

## Questions to resolve

1. Should there be one immutable context per DI scope, or a base context with explicitly derived per-operation contexts such as `ForOrganization(...)`?
2. Where should endpoint-specific route-versus-header precedence be applied: endpoint filters, controller/hub code, or dedicated entry-point factories?
3. How should system/background actors be represented without fabricating user claims?
4. Which existing consumers need the complete context, and which should use narrow projections?
5. Can the existing injected `ClaimsPrincipal` and `IOrgAccessor` be migrated incrementally without parallel sources of truth?
6. What auditing or correlation information belongs here, and what should remain in logging/activity infrastructure?

## Suggested investigation

- Inventory injections and reads of `ClaimsPrincipal`, `IOrgAccessor`, `OrgAccessor`, `IUserAccessor`, and `IHttpContextAccessor`.
- Map the context lifecycle for MVC requests, SignalR connections/invocations, runner jobs, and trusted startup/background processing.
- Identify cases where an explicit route organization must override the header-selected organization.
- Identify services that currently accept user and organization parameters together and determine whether they are application services or domain services.
- Confirm DI scope behavior for SignalR hub invocations and background-job scopes before choosing mutability or factory lifetime.

## Possible implementation phases

1. Document the context model, construction rules, and ownership boundary with focused unit tests.
2. Introduce the canonical context and adapters without changing authorization behavior.
3. Migrate one HTTP feature and one non-HTTP path as representative slices.
4. Remove superseded ambient registrations only after all consumers use the canonical source.

Each phase should be reviewable and behavior-preserving. Do not combine this with unrelated authorization fixes.

## Out of scope

- Changing organization membership storage or claim issuance.
- Per-operation membership database queries or immediate revocation.
- Global tenant query filters.
- New user roles or permission tiers.
- Rewriting domain services around an ambient context.
- Treating a selected organization as authorization by itself.

## Completion criteria

- Every supported entry-point type has an explicit, documented construction path.
- Actor and selected-organization values have one canonical scoped source.
- Narrow context interfaces, if retained, project from that source rather than storing independent state.
- Resource authorization continues to use persisted ownership and existing claims.
- Background and cross-organization jobs retain explicit trusted behavior.
- Tests demonstrate HTTP route/header precedence, SignalR scoping, background context construction, and absence of authorization behavior changes.

