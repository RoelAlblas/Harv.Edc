# ADR-018: Generic Repository and Unit of Work

## Context

Application use cases need persistence operations without depending on Entity Framework or SQL Server. Project use cases also need a clear boundary for grouping persistence changes and committing them.

## Decision

Define generic repository and Unit of Work abstractions in Application. Implement them in Infrastructure using the configured persistence provider. Application handlers coordinate repositories and call `IUnitOfWork.SaveChangesAsync` to commit changes; endpoints do not access persistence directly. Reusable query criteria are passed as specifications through the repository abstraction, following [ADR-015](ADR-015-specification-pattern.md).

## Consequences

- Application workflows can be tested using repository and Unit of Work test doubles.
- Persistence technology remains behind Infrastructure adapters.
- Repository methods should express persistence capabilities rather than feature-specific business workflows.
- Database constraints remain authoritative for concurrent invariants such as ProjectNumber uniqueness.

## Current implementation

Application defines `IRepository<T>` and `IUnitOfWork`. Infrastructure implements them with `GenericRepository<T>`, `EdcDbContext`, and `UnitOfWork`; Project CRUD handlers use these abstractions. EF Core SQL Server migrations are present, and the API applies pending migrations at startup for a configured relational database.
