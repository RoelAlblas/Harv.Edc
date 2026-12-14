# ADR-038: Cross-Aggregate References via Navigation Property and Foreign Key

## Context

Aggregates must reference each other without giving up their boundaries: `Project` → `Employee` (owner), `ControlledDocument` → `Project` and `ControlledDocument` → `Employee` (owner), `Revision` → `Employee` (owner), `Employee` → `User` (optional login). Referencing by raw identifier alone loses the ability to navigate and complicates EF mapping; referencing via lazy-loaded navigation risks hidden queries; and unrestricted deletes could orphan references.

## Decision

Each cross-aggregate reference follows one convention:

- The entity holds both a navigation property typed as the referenced aggregate (`Employee? Owner`) and an explicit `Guid?` foreign key (`OwnerId`). Setting one sets the other in the domain method (constructor, `Patch`, `AssignOwner`).
- EF Core configures `HasOne(reference).WithMany().HasForeignKey(...).OnDelete(DeleteBehavior.Restrict)` — referenced owners cannot be deleted while references exist.
- `Navigation(...).AutoInclude()` eagerly joins the reference so handlers and in-memory consumers see populated navigations without explicit includes.
- Application handlers validate existence of a supplied reference and return `NotFound` for a missing target.
- Deleting a referenced aggregate is a guarded use case: `DeleteEmployeeHandler` returns `Conflict` while the employee still owns projects (checked via `ProjectsByOwnerSpecification`) rather than relying on the database to reject the operation.

## Consequences

- The same five-step pattern applies to every new cross-aggregate reference; no per-relationship invention is needed.
- `Restrict` plus handler-level guards protect referential integrity twice — the API returns a meaningful conflict instead of a database error.
- `AutoInclude` guarantees navigations are populated under EF Core, but in-memory fakes in tests do not replicate joins; handlers that need denormalized values (for example an owner display name) resolve them through the repository instead of trusting the navigation.
- Clearing a reference follows the sparse-patch semantics of [ADR-021](ADR-021-sparse-project-patch-updates.md): `null` in a patch means "no change", so an owner cannot be cleared through patching today.
- Every new handler dependency on a referenced repository must be reflected in test fakes (see [ADR-040](ADR-040-test-infrastructure.md)).

## Current implementation

`EmployeeConfiguration`, `ProjectConfiguration`, `ControlledDocumentConfiguration`, `ReviewConfiguration`, and `ReviewCommentConfiguration` all apply this convention. `ProjectsByOwnerSpecification`, `DocumentsByOwnerSpecification`, and `EmployeeByUserSpecification` query by the foreign key. `DeleteEmployeeHandler` demonstrates the guarded-delete pattern, returning `Error.Conflict("The employee still owns projects.")` when appropriate.
