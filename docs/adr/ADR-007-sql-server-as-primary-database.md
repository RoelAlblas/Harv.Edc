# ADR-007: SQL Server As Primary Database

## Context

The EDC model needs durable relational storage for controlled documents, revisions, lifecycle state, audit references, and relationships between bounded-context records. The other EDC decisions require transactional enforcement of Revision invariants and metadata references to separately stored files.

## Decision

Use Microsoft SQL Server as the primary relational database for EDC business data and metadata. Keep document binaries outside SQL Server as described in [ADR-005](ADR-005-files-stored-outside-database.md). Database access belongs in Infrastructure behind Application abstractions; Domain and API code must not depend directly on SQL Server-specific APIs.

## Consequences

- SQL Server constraints and transactions can support durable relational invariants.
- Schema changes require reviewed, repeatable migrations and a tested backup/restore strategy.
- SQL Server-specific behavior must remain behind Infrastructure boundaries.
- This decision does not select a hosting service, schema, migration tool, or event transport.

## Current implementation

Infrastructure uses the EF Core SQL Server provider and contains `EdcDbContext`, entity mappings, and the migration history. When configured with a relational connection string, the API applies pending migrations at startup via `MigrateAsync`; `dotnet ef database update` remains the explicit path for controlled deployments (see [deployment](../deployment.md)). Without a connection string the app runs on the in-memory provider.

Real SQL Server behavior — migrations, unique constraints, serializable token exchange — is covered by env-gated integration tests in `tests/Harv.Edc.Api.Tests/SqlServer` (run with `EDC_TEST_SQLSERVER`).
