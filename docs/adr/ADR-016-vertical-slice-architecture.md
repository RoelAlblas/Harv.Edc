# ADR-016: Vertical Slice Architecture

## Context

The API and application code contains features that span transport contracts, mapping, validation, use-case orchestration, domain behavior, and persistence. Organizing only by technical type can scatter a feature across the solution and make its responsibilities harder to follow. The solution also uses Clean Architecture, so feature cohesion must not reverse the dependency direction between layers.

## Decision

Organize API and application behavior by feature using a Vertical Slice Architecture within the existing Clean Architecture boundaries. Each feature should keep its related request, input, mapping, validation, error messages, endpoint, and handler close together and named consistently.

For API features, follow this flow:

- The endpoint binds the transport request and delegates.
- The request mapper converts the API request to an application input.
- The application input mapper translates the input to domain concepts where needed.
- The application handler validates the input, coordinates domain behavior and repository/unit-of-work abstractions, and returns `Result<TDto>` for its expected outcome, as described in [ADR-023](ADR-023-application-results-and-api-mapping.md).
- Validators and error messages belong with the layer that owns the rule: transport-shape errors in API, use-case input errors in Application, and business invariants in Domain.
- Shared response DTOs live in Contracts as described in [ADR-022](ADR-022-application-results-in-contracts.md); API endpoints map application results to typed HTTP success responses and Problem Details.

Keep dependencies pointing inward as defined by ADR-008. Vertical slices are an organization and implementation style; they do not require a mediator library and do not by themselves imply full CQRS. Separate command and query models when useful, without requiring separate databases or read models.

Application requests implement the shared request contract and have exactly one handler. Register handlers by assembly scanning and validate handler completeness during startup. API request-body validators are applied through endpoint validation. Required request bodies remain required; field-level validation produces a client error response. API endpoints resolve handlers through `IRequestHandler<TRequest, TResult>`. These conventions are implemented without requiring a mediator library.

## Consequences

- Feature-specific changes are easier to locate and review as related code stays together.
- Each handler can own one use case, supporting focused testing and avoiding broad service classes.
- Some small feature files may have more types than a layer-oriented design; avoid creating abstractions that add indirection without clarifying responsibilities.
- Cross-cutting concerns such as authentication, logging, and persistence remain shared infrastructure rather than being duplicated per slice.
- New features must preserve Clean Architecture project boundaries and domain ownership.

## Current implementation

Project CRUD, Users, and Authorization endpoints are organized by feature. API request DTOs are mapped to Application inputs, handlers are resolved through the shared request-handler interface, and registered handlers are discovered through the BuildingBlocks conventions. Startup validation ensures every Application request has exactly one handler. User administration exposes create, list, get, and update; the user delete handler is not mapped as an API route. Role, permission, and assignment endpoints expose create, list, get, update, and delete.
