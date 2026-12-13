# ADR-024: API Feature Requests and Application Handler Interfaces

## Context

HTTP request bodies have transport-specific requirements such as JSON binding, field validation, and compatibility. Application inputs represent use-case requests and should not become coupled to API binding details. Endpoints that resolve concrete handler classes are also coupled to Application implementation types despite handlers already having a shared request-handler contract.

## Decision

Keep HTTP request DTOs and their validation in the API feature slice. Map request DTOs to Application inputs before invoking the use case. API endpoints resolve handlers through `IRequestHandler<TRequest, TResult>` rather than concrete handler classes. Application request/handler contracts and result DTOs remain independent of API implementation types. Organize request DTOs, mapping, endpoint methods, and routes by feature, following ADR-008 and ADR-016.

Use route groups to apply authorization consistently. Authentication is required for project routes; the `AdminOnly` policy is applied to user, role, permission, relationship, and settings administration routes. The current-user endpoint uses its own self-service policy. Login-link requests, token issuance, and public branding remain anonymous. API validation failures and Application results are translated at the HTTP boundary.

## Consequences

- API request shapes can evolve independently from Application input shapes through explicit mapping.
- Endpoints depend on stable handler interfaces rather than concrete handler classes.
- Mapping adds a small amount of feature-local code but keeps transport and use-case responsibilities distinct.
- Route-group policies make security intent visible and consistent.
- Routes should only be exposed when their corresponding Application handler is registered and available.

## Current implementation

Projects use API-local create and patch request DTOs mapped to Application inputs, and endpoints inject `IRequestHandler<TRequest, TResult>`. Admin-only user routes provide create, list, get-by-ID, and update; `/api/users/me` is separately protected by the self-service policy. Roles, permissions, role-permissions, and user-roles expose create, list, get, update, and delete under `AdminOnly`. The user delete handler is not exposed as a route. Settings updates use an API-local request DTO mapped to the Application input, and settings and branding reads go through the `GetSiteSettings` handler like other use cases. Login-link requests and token issuance are anonymous.
