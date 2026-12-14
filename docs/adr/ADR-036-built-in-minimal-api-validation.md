# ADR-036: Built-In Minimal API Request Validation

## Context

The API previously applied DataAnnotations through an explicit `.ValidateRequest<TRequest>()` endpoint filter. .NET 11 provides built-in Minimal API validation, so maintaining a custom filter duplicated framework behavior. API request DTOs also need to preserve feature-specific rules, including rejection of whitespace-only values and sparse PATCH semantics.

## Decision

Use ASP.NET Core's built-in Minimal API validation for API request DTOs. Register validation once with `AddValidation()` and express transport-boundary constraints with DataAnnotations on the DTOs. Do not require per-endpoint validation filter calls.

Use FluentValidation in concrete application handlers for application inputs and use cases, as described in [ADR-028](ADR-028-fluentvalidation-for-application-inputs.md). API validation improves request feedback at the HTTP boundary but does not replace validation in the Application layer. Custom DataAnnotations attributes are acceptable when built-in attributes cannot express the API's required semantics.

## Consequences

- Endpoint mappings remain focused on HTTP routing and handler invocation rather than validation wiring.
- API DTO validation is applied consistently by the framework.
- API-specific request constraints remain close to the transport DTOs.
- Application validation remains necessary for requests entering through other transports or direct application use.
- Framework-provided validation behavior and response shape are relied upon; integration tests should cover important response semantics.

## Current implementation

`Harv.Edc.Api` registers `Microsoft.Extensions.Validation` and calls `AddValidation()`. Project create and PATCH DTOs use DataAnnotations, including `NonBlankAttribute` and `IValidatableObject` for constraints not expressed by standard annotations. Project endpoints no longer use `.ValidateRequest<TRequest>()`. Application handlers retain their own request validation.
