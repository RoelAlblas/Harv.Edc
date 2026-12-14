# ADR-040: Permission-Based API Authorization

## Status

Accepted and implemented.

## Context

ADR-030 introduced JWT role claims for client-side navigation, but noted that stored permissions did not control API authorization: feature endpoints required either any authenticated user or the `admin` role. This forced a binary model — a user was either an administrator with full access or had no meaningful capabilities. A "Project Manager" who may view projects but not manage users could not be expressed.

The domain already models `Permission`, `Role`, `RolePermission`, and `UserRole` entities in the Authorization context, and administrators could manage them through the UI — but those records had no effect.

## Decision

Permissions are the unit of API authorization for feature endpoints; roles bundle permissions for administrators to assign.

- **Naming.** Permission keys use the `{area}.{operation}` convention: `projects.view`, `projects.create`, `projects.update`, `projects.delete`, `documents.*`, and `reviews.view`/`reviews.manage`. `reviews.manage` intentionally covers all review mutations (start, decide, comment, close) because review participation is further constrained per action by reviewer assignment and document ownership, enforced in the application layer.
- **Token issuance.** `ITokenIssuer.CreateTokenAsync` accepts the user's effective permissions. `LoginLinkService.ExchangeAsync` resolves them via `UserRole → RolePermission → Permission` joins and `JwtAuthenticator` emits one `permission` claim per key, next to the existing role claims.
- **Enforcement.** Each permission key becomes a named authorization policy that requires an authenticated user and a case-insensitive `permission` claim match. Endpoints declare policies, not imperative checks.
- **Scope.** Projects, documents, and revisions map `view`/`create`/`update`/`delete` to the CRUD operations; revisions reuse the `documents.*` permissions. Reviews use `reviews.view`/`reviews.manage`. Administration endpoints (`/api/users`, `/api/roles`, `/api/permissions`, `/api/employees` mutations, `/api/audit`) retain the `admin` role policy; administration is not modelled as permissions. Self-service `GET /api/users/me`, `GET /api/employees/lookup`, and public branding/login endpoints keep their existing rules.
- **Client.** The Blazor client parses `permission` claims from the in-memory token (`LoginSession.HasPermission`) and uses them only for presentation: navigation entries, direct-route checks, dashboard cards, and action buttons. As in ADR-030 this is never an authorization boundary; the API remains authoritative.
- **Snapshot semantics.** Claims reflect assignments at sign-in; role or permission changes take effect at the next sign-in. No revocation or live sync is added.

## Consequences

- Non-admin users can hold granular capabilities (e.g. a Project Manager with only `projects.view`/`documents.view`), and new feature areas follow the same `{area}.{operation}` convention.
- Every feature endpoint must name its policy; forgetting `RequireAuthorization` remains a risk covered by API tests that verify 401/403 behavior.
- The administration surface stays role-based; modelling admin capabilities as permissions is a possible future extension.
- Claims remain a snapshot per ADR-030. Revocation, per-project authorization, and ownership scoping require separate decisions.
- Database-permission seeding is now operationally significant: a new endpoint's permission must exist and be assigned, or nobody can reach it.

## Related decisions

- [ADR-030: JWT Role-Based Navigation](ADR-030-jwt-role-based-navigation.md)
- [ADR-025: Passwordless Email-Link Authentication](ADR-025-passwordless-email-link-authentication.md)
- [API authorization](../authorization.md)
