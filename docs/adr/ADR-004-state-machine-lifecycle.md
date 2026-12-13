# ADR-004: State Machine Lifecycle

## Context

Review, approval, release, and archival are controlled business transitions. Allowing arbitrary status changes could bypass required reviews or approvals and compromise the audit trail. The [document lifecycle](../document-lifecycle.md) defines the states, transition conditions, and business rules.

## Decision

Represent a Revision's lifecycle as an explicit state machine with these states: `Draft`, `Cancelled`, `In Review`, `Approved`, `Released`, `Obsolete`, and `Archived`. Permit only the documented transitions:

| Transition | Required condition |
| --- | --- |
| Draft → In Review | At least one file and all required metadata are present |
| Draft → Cancelled | Cancellation is requested; the Revision and its audit trail are retained |
| In Review → Draft | Review is rejected |
| In Review → Approved | Required reviews are complete and no review comments remain open |
| Approved → Released | The approval workflow and all required approval steps are complete |
| Released → Obsolete | A newer Revision is released |
| Obsolete → Archived | The retention period has expired |

The domain model, not the API or persistence layer, enforces these transitions and the lifecycle invariants. Every status change is recorded in the audit trail. `Cancelled` is terminal and cannot be reactivated. A Released Revision is immutable, cannot return to Draft, and at most one Revision per Controlled Document may be Released at a time.

## Consequences

- Invalid transitions are rejected consistently regardless of the entry point.
- Lifecycle changes require explicit commands and auditable outcomes.
- Adding a state or transition requires updating the lifecycle documentation, model, and tests together.

## Current implementation

Domain provides a reusable `StateMachine<TState, TTrigger, TContext>` with explicit transitions and optional guards; invalid transitions and failed guards raise a domain error. Tests demonstrate transitions with example states. It returns a target state and does not persist state, create audit records, enforce cross-aggregate constraints, or implement the Revision lifecycle. Those remain requirements for a future Revision aggregate.
