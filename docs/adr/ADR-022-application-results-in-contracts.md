# ADR-022: Application Result DTOs in Shared Contracts

## Context

Application use cases return explicit result DTOs, and the API serializes those results as HTTP response bodies. Defining the DTOs only in Application makes the public response contract depend on an implementation-layer namespace. Defining them in API would reverse Clean Architecture dependencies because Application cannot reference API types.

## Decision

Place response DTOs shared by Application and API in `Harv.Edc.Contracts`, including operation-specific result records and list result records. Application may reference Contracts for these result types; API may reference Contracts to expose and serialize them. Contracts must remain independent of Application, Domain, Infrastructure, and API and contain transport contract types only. Do not place `Result<T>` wrappers, handlers, entities, or use-case behavior in Contracts.

Keep result records in the shared `Harv.Edc.Contracts` namespace unless a later ADR establishes feature-specific contract namespaces.

## Consequences

- Application and API agree on the response DTO shape without depending on each other's project.
- Result DTO changes are contract changes and require compatibility review for API clients.
- Contracts is no longer merely a future frontend boundary; it is used by Application and API today.
- Use-case-specific DTO names remain useful for expressing result intent, even when their fields overlap.

## Current implementation

`Harv.Edc.Contracts` contains result records for Projects, Users, Authorization resources, and token issuance. Application and API reference the Contracts project. The records are grouped in source files by feature area and use the `Harv.Edc.Contracts` namespace.
