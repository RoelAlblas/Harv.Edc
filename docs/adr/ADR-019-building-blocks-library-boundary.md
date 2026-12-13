# ADR-019: Building Blocks Library Boundary

## Context

Several application and cross-layer patterns require small generic contracts and utilities. Keeping these together reduces repeated infrastructure code, but an unrestricted shared library could become a dependency hub and undermine Clean Architecture boundaries.

## Decision

Use `Harv.Edc.BuildingBlocks` for framework-light, reusable contracts and primitives that are not specific to a bounded context or transport layer. This includes request/handler/validator contracts, the generic `IMapper<TSource, TDestination>` contract, handler and validator discovery/completeness checks, and generic Result/Error types. Keep feature-specific inputs, handlers, validators, errors, and mapper implementations in their owning feature and layer. Keep ASP.NET-specific endpoint filters and HTTP mapping in API, and keep domain-specific invariants and domain models in Domain.

BuildingBlocks must not depend on Domain, Application, Infrastructure, or API. Other layers may depend on BuildingBlocks as needed, while preserving the inward dependency rules in [ADR-008](ADR-008-clean-architecture-structure.md).

## Consequences

- Generic patterns have one reusable implementation and can be tested independently.
- BuildingBlocks must remain small and independent; it must not become a general-purpose dumping ground.
- Framework-specific behavior stays in its owning adapter layer.
- Adding a dependency from BuildingBlocks to a project layer requires an architectural review.

## Current implementation

`Harv.Edc.BuildingBlocks` contains request, handler, validator, and mapper contracts; assembly scanning and handler completeness validation; generic `Result`, `Result<T>`, and `Error` types; and a FluentValidation-to-error conversion helper. The library targets .NET 11 and references Microsoft DI abstractions and FluentValidation. HTTP mapping and feature-specific mapper implementations remain in the API project; API request validation uses ASP.NET Core's built-in Minimal API validation.
