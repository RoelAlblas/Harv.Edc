# ADR-021: Sparse Project PATCH Updates

## Context

The Project API supports partial changes through an HTTP PATCH endpoint. Requiring a complete Project representation for every change defeats partial-update behavior. ProjectNumber, Name, and Description remain required domain values, so clients must not clear them to null or blank.

## Decision

Treat a Project PATCH body as a sparse set of optional fields. Apply only supplied, non-null, non-blank values; leave omitted fields unchanged. Treat explicit JSON null the same as omission. Reject a body with no effective fields to update and reject supplied blank values. PATCH uses the existing Project response representation and update use case; it is not JSON Merge Patch or JSON Patch.

## Consequences

- Clients may update one or more Project properties without resending the full resource.
- Required Project values cannot be cleared with PATCH.
- Null does not mean clear; it is equivalent to an omitted property.
- Empty updates and blank supplied values return a validation error.
- The API and application layers both validate patch input, and the domain aggregate applies only provided values.

## Current implementation

`PATCH /api/projects/{id}` binds to `ProjectPatchRequest` with nullable string properties. The API validator rejects blank values and an entirely empty patch; the application patch input treats null values as omitted; and `Project.Patch` changes only non-null fields. Integration and application tests verify these semantics.
