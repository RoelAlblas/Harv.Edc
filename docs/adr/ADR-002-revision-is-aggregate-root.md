# ADR-002: Revision Is Aggregate Root

## Context

A Revision owns a controlled version of document content and has its own lifecycle, review and approval gates, release rules, and immutable released state. The [bounded-context overview](../bounded-contexts.md) currently sketches Revisions under `ControlledDocument`, while the [lifecycle](../document-lifecycle.md) defines rules per Revision.

## Decision

Treat each Revision as an aggregate root and the consistency boundary for its lifecycle and content. `ControlledDocument` remains the document identity and revision-lineage record; it may refer to Revision IDs, but it does not directly mutate a Revision's state. Operations that change a Revision must go through that Revision's root and enforce its invariants. Other bounded contexts refer to a Revision by ID rather than modifying its state directly.

This decision supersedes the nested `ControlledDocument → Revisions` aggregate sketch in `bounded-contexts.md`.

## Consequences

- Revision status transitions and immutability can be enforced in one place.
- A Controlled Document can have multiple independent Revision lifecycles, with at most one Released Revision at a time.
- The model and persistence design must represent the relationship between a document and its revisions without allowing cross-aggregate mutation.

## Current implementation

Implemented: `Revision` is a sealed `AggregateRoot` with its own `DbSet`/`IRepository<Revision>` and owns its lifecycle state (transitions in `Revision`, persistence via the revision repository). `ControlledDocument` keeps a read-only `IReadOnlyCollection<Revision>` navigation for membership: `AddRevision`/`RemoveRevision` own creation and removal, and `ReleaseRevision` enforces the BR-004 "one released revision per document" rule (the single cross-revision invariant the document legitimately coordinates). Review/workflow handlers reach the revision through the `IReviewSubject` adapter rather than mutating it via the document. `GenericRepository.UpdateAsync` marks only the aggregate root modified, so updating a document cannot cascade-update detached revisions.
