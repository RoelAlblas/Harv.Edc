# ADR-011: Shared Contracts Project

## Context

Application and API need to agree on shared response shapes, and the API and frontend need a stable public contract. Duplicating shared contracts independently risks drift, while sharing Domain entities would expose internal business models as transport contracts and couple clients to backend implementation details.

## Decision

Create a dedicated `Harv.Edc.Contracts` project for public API transport contracts, including shared response DTOs and contract-level enums where required. The API, Application, and frontend may reference this project. It must not contain Domain entities, persistence models, business rules, handlers, or application services. Keep contracts stable and evolve them with compatibility in mind, following [ADR-013](ADR-013-api-first-architecture.md) and [ADR-022](ADR-022-application-results-in-contracts.md).

## Consequences

- Application and API use one definition of each shared response DTO; API-specific request DTOs remain in the API feature slice unless they are intentionally shared with clients.
- Contract changes become explicit cross-component changes that require compatibility review.
- The Contracts project remains independent of Domain and Infrastructure implementation details.
- Application may depend on Contracts for result DTO types, but Contracts must not depend on Application.

## Current implementation

The solution contains `Harv.Edc.Contracts`, referenced by Application and API for shared result DTOs and by the Blazor client. API request DTOs generally remain in their API feature slices and map to Application inputs.
