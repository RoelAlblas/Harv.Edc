# ADR-033: Review Aggregate

## Context

The [document lifecycle](../document-lifecycle.md) and [bounded contexts](../bounded-contexts.md) define a Review context that reviews a Revision before approval. Business rules require that a Revision is reviewed by one or more Reviewers, that no open Review Comments may remain at approval (BR-006), and that rejection returns the Revision to Draft. For ISO 9001 clause 7.5 (control of documented information), review activity must be attributable to named persons and protected against bypass.

## Decision

`Review` is implemented as a separate aggregate root that references a `Revision` by ID, per ADR-002. The Review owns two child entities: `Reviewer` (an assigned `Employee` with an immutable `ReviewDecision`) and `ReviewComment` (authored by an `Employee`, with status Open/Accepted/Rejected/Closed per the glossary).

### Rules

- A Review requires at least one distinct assigned Reviewer and records which Employee started it.
- All assigned Reviewers are required; a Review completes only when every Reviewer has Accepted **and** no Open comments remain.
- Any Rejection immediately rejects the whole Review.
- Review decisions are immutable once submitted.
- A completed or rejected Review is immutable; comments and decisions can no longer change.
- Only assigned Reviewers and the document Owner may comment; only the comment author or the Owner may close a comment (enforced by the application layer, which knows document ownership).
- The document Owner cannot be assigned as Reviewer (segregation of duties / four-eyes principle), enforced in `StartReviewHandler`.
- At most one InProgress Review exists per Revision, enforced by handler check and unique filtered index `UX_Reviews_ActiveRevision`.
- Review outcomes drive the Revision: completion calls `Revision.Approve()`, rejection calls `Revision.Reject()` (In Review → Draft), after which a new Review may be started.

### Events

`ReviewStarted`, `ReviewDecisionSubmitted`, `ReviewCompleted`, `ReviewRejected`, `ReviewCommentAdded`, `ReviewCommentClosed`. Each carries the acting Employee's ID for audit attribution.

## Consequences

- The Review context has one consistency boundary; comment state and decisions cannot contradict each other.
- Revisions stay decoupled from review details; other contexts reference the Revision by ID.
- Employee is the identity for all review attribution; API actions resolve the caller's `Employee` via their user link, so only users linked to an employee record can perform review actions.
- Future extensions (optional reviewers, review deadlines, delegating a review) fit inside the aggregate without changing other contexts.
