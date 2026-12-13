# ADR-022: Generic Rule-Based Request Validation

Application input validation now uses FluentValidation as described in [ADR-028](ADR-028-fluentvalidation-for-application-inputs.md); the original decision remains applicable to the reusable BuildingBlocks primitives.

## Context

Application features need request validation, but each feature should not have to reimplement rule evaluation, error collection, and grouping. Moving feature-specific validators or messages into a shared library would couple `Harv.Edc.BuildingBlocks` to application concerns and weaken the boundary defined in [ADR-019](ADR-019-building-blocks-library-boundary.md).

## Decision

Provide framework-independent, generic rule-based validation primitives in `Harv.Edc.BuildingBlocks`. A rule may validate a selected member or the request as a whole. The generic validator evaluates all rules and returns failures grouped by member name in the existing `IRequestValidator<TRequest>` error format.

Feature-specific rules, request types, member names, and error messages remain in their owning application feature. BuildingBlocks contains only the reusable rule representation and evaluation mechanics; it must not reference feature or transport-layer projects.

## Consequences

- Feature validators can declare rules without duplicating evaluation and error aggregation logic.
- Multiple failures for one member can be returned together, and request-level rules are supported.
- Feature-specific validation semantics and wording remain close to the feature that owns them.
- The generic validation primitives remain independently testable and framework-neutral.
- BuildingBlocks should gain only validation capabilities that are broadly reusable; specialized validation policies remain in their owning layer.

## Current implementation

`ValidationRule<TRequest>` and `RuleBasedRequestValidator<TRequest>` remain available in BuildingBlocks and are covered by its tests. Application input validation instead uses FluentValidation validators owned by each feature. Register validators in `AddApplication` and invoke them explicitly in the concrete handler with the request cancellation token. Convert failures to the existing grouped validation error format before performing use-case operations. Keep domain invariants in Domain and transport validation in API.
