# ADR-054: Polymorphic Review Subjects

## Status

Implemented. The motivating second subject (`PasswordResetRequest`) remains future work; the polymorphism itself is in place.

## Context

The Review aggregate ([ADR-033](ADR-033-review-aggregate.md)) implements the authorization flow: assigned reviewers, comments, immutable decisions, and completion rules. That flow is more valuable than the entity it currently serves — the same "request → review → decision" applies to other subjects, for example an audited password-reset request that must be approved before a reset link is issued. The coupling to documents sits in three places:

- `Review.RevisionId` hardcodes the subject to a single entity type.
- The application handlers (`StartReviewHandler`, `SubmitReviewDecisionHandler`, `CloseReviewCommentHandler`) load `ControlledDocument`/`Revision` via `ReviewGraph` and imperatively call `Revision.StartReview()`, `Approve()`, `Reject()`, and `Sign()`. Subject-specific rules ("the owner may not review", "a file must be attached") live there too.
- Routes are nested under `/api/documents/{documentId}/revisions/{revisionId}/reviews`.

## Decision

Reviews attach to a polymorphic **subject** instead of a `Revision`.

- `Review.RevisionId` becomes `(SubjectType, SubjectId)`; `ReviewSubjectType` is an enum starting with `Revision`, with `PasswordResetRequest` as the motivating second subject. Domain events carry the same pair instead of `RevisionId`. `ReviewResult`, `ReviewsByRevisionSpecification`, and the filtered `UX_Reviews_ActiveRevision` index generalize accordingly.
- Subject-specific behavior moves behind an `IReviewSubject` adapter, resolved by `SubjectType` through DI: `ValidateStartAsync` (subject rules such as "owner may not review"), `OnStartedAsync`, `OnCompletedAsync`, and `OnRejectedAsync`. `RevisionReviewSubject` holds the current document logic (`Revision.StartReview`, `Approve`, `Reject`, `Sign`). The shared handlers stay thin and synchronous; review completion and subject transition remain in a single transaction, preserving the audit invariant of [ADR-047](ADR-047-audit-based-digital-signatures.md).
- A `PasswordResetRequest` aggregate (`Requested → InReview → Approved/Denied`) implements the second subject: `OnCompleted` approves the request and only then issues the `PasswordResetToken`; `OnRejected` denies it. Segregation of duties (requester may not be a reviewer) mirrors the document-owner rule.
- Routes stay subject-nested (`/api/.../{subjectId}/reviews` per subject type): each bounded context owns its URL space and the existing document routes keep working.

## Consequences

- `SubjectId` cannot be a real foreign key; referential integrity and SQL joins across subject types are lost. This is acceptable because loading goes through repositories, and the filtered unique index on `(SubjectType, SubjectId)` where `Status = InProgress` preserves the one-active-review invariant.
- The review flow is reusable without duplicating aggregate internals; a new subject costs one adapter implementation and its own aggregate.
- `ReviewComment.Anchor` is revision-specific; it remains optional and simply goes unused for other subjects.
- Alternatives considered: per-subject review tables (full FK integrity — rejected, it fragments the shared flow the organization cares about), and driving subject transitions purely through asynchronous domain events per [ADR-006](ADR-006-domain-events-for-cross-context-communication.md) — rejected, because synchronous consistency between review outcome and subject state suits the audit trail better.

## Implementation notes

- Shared `SubjectType` enum lives in `Domain/Common` and is also used by `ApprovalWorkflow` (ADR-055); the workflow-only `ApprovalSubjectType` was removed.
- `Review` carries `(SubjectType, SubjectId)`; all review domain events carry the pair. `ReviewsBySubjectSpecification` and the filtered unique index `UX_Reviews_ActiveSubject` on `(SubjectType, SubjectId)` preserve the one-active-review invariant; the `Revision` foreign key was dropped.
- The `IReviewSubject` adapter merged with ADR-055's `IApprovalSubject` into one interface (`Application/Reviews/Common`): `LoadAsync` returns a `ReviewSubjectInfo` (parent, assigned route, project scope, owners, restricted reviewer — covering `ValidateStartAsync`); `ResolveAssigneeAsync` resolves symbolic assignees; `OnReviewStartedAsync`, `OnDecisionSignedAsync`, `OnReviewCompletedAsync`, `OnReviewRejectedAsync`, and `OnWorkflowTerminatedAsync` own the subject transitions. `RevisionReviewSubject` holds the document/revision logic.
- `StartReviewInput`, `ListReviewsInput`, `StartApprovalWorkflowInput`, and `ListApprovalWorkflowsInput` take `(SubjectType, SubjectId, ParentId?)`; the existing document-nested routes keep working by passing `(Revision, revisionId, documentId)`. Review comment/decision inputs keep their route context fields.
- `ApprovalRouteScopeType` gained `Global` for routes not bound to a project (needed once subjects are not project-bound).

## Related decisions

- [ADR-033: Review Aggregate](ADR-033-review-aggregate.md)
- [ADR-045: Review Decision Acts As Approval](ADR-045-review-decision-acts-as-approval.md)
- [ADR-006: Domain Events for Cross-Context Communication](ADR-006-domain-events-for-cross-context-communication.md)
- [ADR-047: Audit-Based Digital Signatures](ADR-047-audit-based-digital-signatures.md)
