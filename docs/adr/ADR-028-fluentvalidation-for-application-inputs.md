# ADR-028: FluentValidation for Application Inputs

## Context

Application use cases need to validate their inputs independently of the HTTP transport. The generic rule-based validation primitives described in [ADR-035](ADR-035-rule-based-request-validation.md) provide reusable mechanics, but feature-specific application validation benefits from FluentValidation's declarative rules and asynchronous validation support. API boundary validation remains a separate concern as described in [ADR-036](ADR-036-built-in-minimal-api-validation.md).

## Decision

Use FluentValidation for application input validation. Keep validators and their rules in the application feature that owns the input, and register them as `IValidator<TInput>` in `AddApplication`.

Inject and invoke the validator explicitly in the concrete handler, passing the request cancellation token before performing use-case operations. Convert validation failures into the existing grouped validation-error format. Do not rely on a `ValidatedRequestHandler` inheritance layer: validation must be possible in the concrete handler.

Keep domain invariants in the Domain layer and HTTP binding and transport constraints in the API. API validation does not replace Application validation, since use cases can be called through other transports or directly. Existing generic BuildingBlocks validation primitives remain available, but are not the chosen mechanism for these Application validators.

## Consequences

- Feature-local rules can use FluentValidation without coupling API request DTOs or Domain entities to it.
- Concrete handlers must explicitly invoke their validators and register them for dependency injection; missing wiring can leave an input unvalidated.
- Grouped field errors and request-level errors remain compatible with existing Application result and API error handling.
- Some constraints may be expressed at both API and Application boundaries and must be kept consistent.
- Application and BuildingBlocks reference FluentValidation; the generic rule-based validation primitives themselves remain separate from it.

## Current implementation

Project create and PATCH, login, settings, and user and authorization create/update inputs have registered validators invoked by their handlers. PATCH validation accepts omitted fields, rejects blank supplied values, and requires at least one field. The BuildingBlocks `ValidateErrorAsync` helper converts FluentValidation failures into grouped `Error.Validation` results for handlers to return directly. An exception-based `ValidateInputAsync` helper also remains in Application. Empty relationship IDs and invalid mutation inputs produce validation failures rather than domain-rule failures. Application tests cover registration, error grouping, cancellation propagation, and validation before persistence.

## Related decisions

- [ADR-019: Building Blocks Library Boundary](ADR-019-building-blocks-library-boundary.md)
- [ADR-035: Generic Rule-Based Request Validation](ADR-035-rule-based-request-validation.md)
- [ADR-036: Built-In Minimal API Request Validation](ADR-036-built-in-minimal-api-validation.md)
