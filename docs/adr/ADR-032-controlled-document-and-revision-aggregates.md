# ADR-032: Controlled Document and Revision Aggregates

## Context

Controlled Documents are the core entities in the EDC system. They represent formal documents under control whose changes, reviews, approvals, and distribution are recorded.

The Document Management Context (see [bounded contexts](../bounded-contexts.md)) defines two aggregates:
- **ControlledDocument**: The document itself with metadata and classification
- **Revision**: A specific version of the document with lifecycle status

The [document lifecycle](../document-lifecycle.md) defines the state machine for Revisions:
Draft → In Review → Approved → Released → Obsolete → Archived

## Decision

ControlledDocument and Revision are implemented as separate aggregates in the Domain layer.

### ControlledDocument Aggregate

The ControlledDocument aggregate contains:
- **DocumentNumber**: Unique identifier for the document
- **Title**: Human-readable document title
- **Classification**: Document classification/category
- **ProjectId**: Reference to the owning Project
- **Revisions**: Collection of Revision entities

ControlledDocument raises domain events:
- `DocumentCreated`
- `RevisionCreated` (when a new Revision is added)

### Revision Aggregate

The Revision aggregate contains:
- **RevisionNumber**: Version identifier (A, B, C, 0, 1, 2, etc.)
- **Status**: Lifecycle status (Draft, Cancelled, In Review, Approved, Released, Obsolete, Archived)
- **FileReference**: Reference to stored file content (files stored outside database per ADR-005)
- **CreatedDate**: When the revision was created
- **Metadata**: Additional revision-specific metadata

Revision raises domain events:
- `RevisionCreated`
- `RevisionUpdated`
- `RevisionReleased`
- `RevisionArchived`
- `RevisionCancelled`

### Business Rules

- A Controlled Document must contain at least one Revision (BR-001)
- A Revision is always in exactly one status (BR-002)
- A Released Revision is immutable (BR-003)
- Only one Released Revision may be active per Controlled Document (BR-004)
- Documents and Revisions are never permanently deleted through normal business operations (BR-011, ADR-003)

## Consequences

- Documents are organized under Projects (1 Project → N Documents)
- Each Document has multiple Revisions over time
- Revision lifecycle is complex with review, approval, and distribution workflows
- File content is stored outside the database (file system or blob storage)
- Audit trail is maintained for all status changes
- Documents cannot be deleted, only archived or cancelled

## Current implementation

ControlledDocument and Revision aggregates are documented but not yet implemented in C#. The Project aggregate is implemented and ready to receive Document associations.

Implementation will require:
- Domain entities for ControlledDocument and Revision
- State machine for Revision lifecycle
- File storage abstraction (IFileStorage)
- Integration with Review, Approval, and Distribution contexts
- Audit trail infrastructure
