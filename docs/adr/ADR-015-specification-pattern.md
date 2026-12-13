# ADR-015: Specification Pattern

## Context

Query criteria and reusable business predicates should not be duplicated across repositories or application code. The Domain already defines `ISpecification<T>` as an expression-based predicate, and the generic repository exposes `FindAsync` to accept one.

## Decision

Use the Specification pattern to encapsulate reusable predicates as `Expression<Func<T, bool>>` implementations of `ISpecification<T>`. Compose specifications with `And`, `Or`, and `Not` where appropriate, and pass them through repository abstractions rather than embedding query rules in repository implementations.

Specifications must remain independent of Entity Framework and other persistence APIs. Infrastructure implementations must apply the expression to the query provider so it can be translated to SQL; they must not compile the expression and filter database results in memory. Specifications do not replace aggregate invariants or database constraints.

## Consequences

- Query predicates can be reused and tested independently of persistence.
- Repository abstractions remain generic instead of growing methods for every query variation.
- Expressions used against a database provider must be translatable by that provider.
- Aggregate invariants and concurrency-sensitive constraints must still be enforced by the domain model and database, respectively.

## Current implementation

The Domain project contains `ISpecification<T>` and a base `Specification<T>` with `And`, `Or`, and `Not` composition. `IRepository<T>.FindAsync` accepts a specification, and Infrastructure's EF Core `GenericRepository<T>` applies its expression to the query provider. The optional `projectNumber` filter on `GET /api/projects` uses `ProjectNumberSpecification` for an exact match; omitting it preserves the unfiltered list. SQL Server's configured case-sensitive project-number collation applies. The specification API remains persistence-independent.
