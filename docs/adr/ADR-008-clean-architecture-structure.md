# ADR-008: Clean Architecture Structure

## Context

The EDC system has distinct domain rules, use cases, external integrations, and HTTP/API concerns. The solution already separates projects into Domain, Application, Infrastructure, and API, while the EDC [bounded-context documentation](../bounded-contexts.md) describes domain ownership and responsibilities.

## Decision

Use Clean Architecture with dependencies pointing inward:

- **Domain** contains EDC concepts, invariants, and lifecycle rules; it depends on no outer layer.
- **Application** coordinates use cases and defines abstractions required by those use cases; it depends on Domain.
- **Infrastructure** implements persistence, file storage, and other external adapters; it depends inward on Application/Domain abstractions.
- **API** handles transport concerns and composes the application and infrastructure at the entry point; business rules remain outside endpoint code.

Bounded contexts own their models and rules within this structure. Cross-context communication follows [ADR-006](ADR-006-domain-events-for-cross-context-communication.md). Tests should verify domain rules independently and exercise adapters and API behavior at their respective boundaries.

## Consequences

- Business rules can be tested without a database, file store, or web server.
- Infrastructure and transport implementations can change without moving domain rules outward.
- Dependency direction and project references must be reviewed as part of architectural changes.

## Current implementation

The solution has separate Domain, Application, Infrastructure, API, BuildingBlocks, Contracts, and Blazor WebAssembly client projects. Application depends on Domain, BuildingBlocks, and Contracts; Infrastructure implements Application abstractions; API composes the backend layers. Project CRUD and other use cases are exposed through the API. EF Core migrations are present and are applied at API startup for a configured relational database; migration state depends on the deployment.
