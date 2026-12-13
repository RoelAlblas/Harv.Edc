# ADR-017: Case-Sensitive Project Number Uniqueness

## Context

Each Project must have a unique ProjectNumber. The comparison behavior must be explicit, and uniqueness must remain correct when concurrent requests attempt to create or update projects.

## Decision

Enforce ProjectNumber uniqueness in SQL Server with a unique index using a case-sensitive collation. Project numbers that differ only by letter casing are distinct values. The database constraint is authoritative; application-side checks may improve user feedback but must not replace the constraint.

## Consequences

- Concurrent writes cannot persist duplicate ProjectNumbers under the selected comparison rules.
- `p-100` and `P-100` are considered different values.
- The database schema must retain the configured case-sensitive collation and unique index through migrations.
- Persistence conflicts should be translated to a suitable application/API conflict response.

## Current implementation

`ProjectConfiguration` configures `ProjectNumber` with `Latin1_General_100_CS_AS` and a unique index named `UX_Projects_ProjectNumber`. The initial EF Core migration includes both. The API applies pending migrations at startup for a configured relational database; verify migration state in each deployment before relying on the constraint.
