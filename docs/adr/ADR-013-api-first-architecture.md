# ADR-013: API First Architecture

## Context

The EDC frontend and any future clients need a stable boundary to backend capabilities. Building frontend features against internal Application or Domain implementations would couple clients to backend internals and make future clients harder to support.

## Decision

Treat the EDC API as the public integration boundary and define its contract before implementing or changing dependent frontend capabilities. Document and expose the HTTP API through an OpenAPI specification. Keep API request DTOs in their API feature slices, as decided in [ADR-024](ADR-024-api-feature-requests-and-handler-interfaces.md), and shared response DTOs in the contracts project defined by [ADR-011](ADR-011-shared-contracts-project.md). The Blazor frontend selected in [ADR-012](ADR-012-blazor-chosen-as-primary-frontend.md), and any future client, communicates with backend capabilities through this API; clients do not reference backend Domain or Infrastructure projects or access the database directly.

Design API changes for compatibility. Breaking changes require an explicit versioning and migration strategy before affected clients are updated.

## Consequences

- API contracts can be reviewed and validated independently of frontend implementation.
- The API can support additional clients without exposing backend internals.
- OpenAPI documentation and shared DTO contracts must be kept consistent with implemented endpoints.
- Frontend features depend on API availability and must handle network errors and API evolution.

## Current implementation

The API project uses Minimal APIs and OpenAPI. It exposes passwordless email-link authentication, Project CRUD, and the currently implemented Users and Authorization operations. API request DTOs are feature-local; shared result DTOs are in `Harv.Edc.Contracts`, referenced by Application and API. The Blazor WebAssembly frontend calls the API. Authentication is described in [ADR-025](ADR-025-passwordless-email-link-authentication.md).
