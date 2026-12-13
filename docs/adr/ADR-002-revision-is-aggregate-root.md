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

The current Domain project contains the `Project` aggregate but no Revision model. This aggregate boundary is a target decision and has not yet been implemented for Revision.
