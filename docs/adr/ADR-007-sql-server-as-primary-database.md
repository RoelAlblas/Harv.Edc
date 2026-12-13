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

Infrastructure uses the EF Core SQL Server provider and contains `EdcDbContext`, entity mappings, and migrations, including the initial schema and settings migrations. When configured with a relational database, the API applies pending migrations at startup. A connection string and access to a suitable database are required for database-backed operations; the repository alone does not establish whether a particular deployment has applied its migrations.
