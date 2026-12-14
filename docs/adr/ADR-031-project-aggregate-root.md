# ADR-031: Project Aggregate Root

## Context

Projects are the top-level organizational unit for Controlled Documents in the EDC system. Each project groups documents that belong to a specific customer engagement or initiative.

The Projects Context (see [bounded contexts](../bounded-contexts.md)) defines Project as an aggregate with the following attributes:
- ProjectNumber
- Name
- Customer
- Status

## Decision

Project is implemented as an Aggregate Root in the Domain layer. It owns its lifecycle and enforces business rules related to project management.

The Project aggregate contains:
- **ProjectNumber**: Unique identifier for the project (case-sensitive uniqueness per ADR-017)
- **Name**: Human-readable project name
- **Customer**: Customer information (may be expanded in future)
- **Status**: Project status (Active, Archived, etc.)

Project creation raises a `ProjectCreated` domain event. Project archival raises a `ProjectArchived` domain event.

## Consequences

- Project is the entry point for document organization
- All documents must belong to exactly one Project
- Project lifecycle is independent of Document lifecycle
- Project metadata changes do not affect Document revisions
- Customer information is managed at the Project level

## Current implementation

The `Project` aggregate is implemented in `src/Harv.Edc.Domain/Projects/Project.cs`. It currently supports:
- Creation with ProjectNumber, Name, and Description
- Update and Patch operations
- Domain event: `ProjectCreated`

The Project entity is persisted via EF Core in the Infrastructure layer. Project endpoints are exposed via the API at `/api/projects`.

Future extensions may add Customer entity, ProjectStatus enum, and additional metadata fields.
