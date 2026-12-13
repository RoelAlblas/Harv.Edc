# ADR-003: Documents Are Never Deleted

## Context

The EDC system must preserve the history needed for audit, compliance, and traceability. The [lifecycle](../document-lifecycle.md) now defines `Cancelled` as the non-destructive outcome for a Draft Revision that should no longer proceed.

## Decision

Registered Controlled Documents and Revisions are never permanently deleted through normal business operations. A request to remove a Draft Revision transitions it to `Cancelled`; its identity and audit trail are retained. Archiving changes availability and lifecycle status; it does not erase the record. Any exceptional disposal required by law must be handled through a separately authorized retention/compliance process, not an ordinary delete command.

The `Cancelled` status is terminal: a cancelled Revision cannot be edited, reviewed, approved, released, or reactivated.

## Consequences

- Document and Revision history remains traceable, including cancelled drafts.
- Consumers must preserve and account for cancelled Revisions in audit and traceability views.
- Retention and access policies must distinguish archival from deletion and govern stored file content as well as metadata.

## Current implementation

EDC document and Revision persistence and deletion behavior are not yet implemented. This policy must be enforced when those features are introduced; normal EDC operations must not permanently delete registered records.
