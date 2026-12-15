# ADR-044: Revision Lifecycle Transition Endpoints

## Context

Controlled documents move through a state machine (Draft → In Review → Approved
→ Released → Obsolete → Archived, plus Cancelled; see
[document-lifecycle](../document-lifecycle.md) and
[ADR-004](ADR-004-state-machine-lifecycle.md)). ISO 9001 §7.5 environments need
traceability for *why* a status changed and *when* a revision became effective,
and the API needed a uniform way to expose the transitions.

## Decision

- Each lifecycle transition is a dedicated `POST /api/revisions/{id}/{transition}`
  endpoint (`release`, `obsolete`, `archive`, `cancel`) that accepts a shared
  `RevisionTransitionRequest` body with a required `Reason`. `release`
  additionally accepts an optional `EffectiveDate`.
- The reason is validated as non-blank in the request record (`[NonBlank]`) and
  enforced again in the domain (`RequiredReason`), and it is stored on the
  `RevisionStatusChanged` audit event. `Cancel` also persists it on
  `Revision.CancelledReason`, because the reason is the only explanation a
  terminal cancelled revision carries.
- `Release` requires a file reference, mirroring the `StartReview` guard.
- BR-004 (only one released revision per document) is enforced inside the
  `ControlledDocument` aggregate: `ReleaseRevision` marks every other released
  revision `Obsolete` with the generated reason
  `Superseded by released revision {number}.` in the same transaction, so the
  invariant can never be violated across aggregates.
- `EffectiveDate` records the intended in-force date, which may differ from
  `ReleasedDate` (the registration timestamp).

## Consequences

- Every transition appears in the audit trail with actor, reason, and timestamp.
- The auto-obsolete behavior means a release has side effects on sibling
  revisions; callers see the updated sibling states only after reloading.
- Review transitions (`start-review`, `approve`, `reject`) do not take a reason:
  the review records and comments carry the motivation.
- A separate approval workflow step (BR-005/BR-007) is deliberately deferred;
  see [ADR-045](ADR-045-review-decision-acts-as-approval.md).
