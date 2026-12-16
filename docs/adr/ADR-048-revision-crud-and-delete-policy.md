# ADR-048: Revision CRUD API and Delete Policy

## Context

Revisions were initially only manageable as children of the ControlledDocument aggregate (create via `POST /api/documents/{id}/revisions`, read via the document response). Day-to-day document control requires editing Draft revisions (correcting a revision number or file reference before review) and removing revisions that were created by mistake, without going through the document aggregate. At the same time, ISO 9001 clause 7.5 and ADR-003 (documents are never deleted) require that once a revision has entered review it is part of the audited history and may never physically disappear.

## Decision

Revisions are exposed as a first-class resource: `GET/POST /api/revisions`, `GET/PATCH/DELETE /api/revisions/{id}`, with an optional `?documentId=` filter. The endpoints reuse the `documents.view/create/update/delete` permissions — a revision has no separate permission namespace because it cannot exist outside a document.

### Rules

- `PATCH` (revision number, file reference, metadata, owner) is allowed only while the Revision is in **Draft** status, enforced by `Revision.EnsureDraft` in the domain.
- `DELETE` is allowed only while the Revision is in **Draft** and has **no reviews**. Once review activity exists the revision is part of the audited record and must be withdrawn via `Cancel()` instead of deleted.
- Edits and deletes raise `RevisionUpdated` / `RevisionDeleted` domain events carrying `ActorEmployeeId`, resolved from the caller's JWT subject (same mechanism as the review endpoints), so every mutation lands in the audit trail (ADR-034).
- Deletion physically removes the row; the audit record of `RevisionCreated`, `RevisionUpdated` and `RevisionDeleted` remains, so the deletion itself is traceable.

## Consequences

- ADR-003/BR-011 are refined, not reversed: "never deleted" applies to revisions that have left Draft or carry review history; pre-review drafts may be physically removed.
- The document aggregate stays the transactional boundary for creation (`ControlledDocument.AddRevision`), while patch/delete operate directly on the `Revision` aggregate root per ADR-002.
- Clients get a flat list view of all revisions across documents, which the Blazor UI uses for the `/revisions` administration page.
