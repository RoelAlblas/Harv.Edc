# ADR-055: Approval Routes and Sequential Workflows

## Context

[ADR-045](ADR-045-review-decision-acts-as-approval.md) deliberately deferred the
Approval context: the review decision acted as the approval. That no longer fits —
organizations need a configurable, enforced sign-off sequence: e.g. review by a
first reviewer, review by a second reviewer, then final approval by the document's
author. [bounded-contexts](../bounded-contexts.md) already reserves the Approval
context (`ApprovalWorkflow` + `ApprovalStep`, "Approval Route") and BR-005/BR-007
describe required approval steps. ADR-045 prescribes introducing this as a new
aggregate rather than overloading `Review`.

Requirements gathered for this design:

- Multiple named routes per project; a Controlled Document is assigned one route
  (assignment per *group* of documents is a possible future extension).
- Steps run strictly sequentially; a step can hold several assignees with a
  per-step completion rule (`All` must accept, or `Any` one suffices).
- Assignees can be concrete employees or symbolic (`Initiator`, `DocumentOwner`,
  `RevisionOwner`), resolved when the workflow starts — the "back to the author
  for approval" case requires symbolic assignment.
- Each step defines what rejection does: return the revision to Draft, restart
  the whole workflow, return to an earlier step, or terminate the revision.
- The assigned route is the default but not absolute: ad-hoc reviews remain
  possible, and a workflow may be started from a different route or a custom
  step list.

## Decision

### `ApprovalRoute` (template)

New aggregate root in the Approval context. A route belongs to a scope —
`(ScopeType, ScopeId)` — currently `Project` only (multiple per project
allowed); other scopes can be added for non-document subjects. A route has a
`Name` and owns ordered `ApprovalRouteStep` entities. Each step defines:

- `Order`, `Name`, `Kind` (`Review` — comments expected, or `Approval` — formal
  sign-off; the kind controls the `SignatureMeaning` recorded per decision),
- `CompletionRule` (`All` | `Any`),
- `OnRejection` (`ReturnForRevision` | `RestartWorkflow` | `ReturnToStep` |
  `Terminate`) plus `ReturnToStepOrder` for `ReturnToStep`,
- `Assignees`: `ApprovalRouteAssignee` children with `AssigneeKind`
  (`Employee` | `Initiator` | `DocumentOwner` | `RevisionOwner`) and an optional
  `EmployeeId`.

`ControlledDocument` gains a nullable `ApprovalRouteId` assigning the default
route (patchable, `documents.update`).

### `ApprovalWorkflow` (runtime instance)

New aggregate root, one active instance per subject. Workflows attach to a
polymorphic **subject** `(SubjectType, SubjectId)` — starting with `Revision`,
mirroring [ADR-054](ADR-054-polymorphic-review-subjects.md). Other approvable
entities (e.g. employee onboarding, third-party application access requests)
plug in through the `IReviewSubject` adapter in the application layer
(ADR-054) that owns subject-specific behaviour: loading, symbolic-assignee
resolution, the restricted reviewer (segregation of duties), and the subject
transitions `Begin` / `Approve` / `Return` / `Terminate`.

On start the workflow stores a **snapshot** of the route's steps as
`ApprovalWorkflowStep` children with symbolic assignees already resolved to
concrete `EmployeeId`s (`ApprovalWorkflowAssignee`); later route changes never
mutate running workflows. `RouteId` is nullable — a workflow may also be
started from a different route or a caller-supplied custom step list (the
"default, not absolute" rule).

Every active step materializes as a regular `Review` (`ApprovalWorkflowStep.
ReviewId`), reusing reviewers, comments, immutable decisions and per-decision
signatures. When a step's review completes, the workflow advances to the next
step and its `Review` is created; when the last step completes the subject's
`Approve` transition runs (`Revision.Approve()`). Because steps are sequential,
the one-active-review per-subject invariant is preserved. Reviews are
polymorphic per ADR-054 (implemented), so step materialization follows
subjects automatically.

Rejection applies the step's `OnRejection`: `ReturnForRevision` rejects the
workflow and calls `Revision.Reject()` (→ Draft); `RestartWorkflow` and
`ReturnToStep` reset the affected steps to `Pending`, activate the target step
and start a fresh `Review` while the revision stays `InReview`; `Terminate`
rejects the workflow and cancels the revision (`Revision.Cancel` now also
accepts `InReview`). In all reset cases the rejected `Review` itself remains
the audit record.

`Any`-quorum steps end on the first acceptance: the application layer calls the
new `Review.Conclude(actor)` (requires at least one `Accepted` and no open
comments), because `Review`'s own invariant still requires all reviewers for
natural completion.

### Boundary decisions

- Segregation of duties (owner may not review) applies to `Review`-kind steps
  only. `Approval`-kind steps deliberately allow `DocumentOwner`/`Initiator`:
  "the author signs off after the reviews" is the motivating case.
- `SignatureMeaning` gains `ApprovalAcceptance`/`ApprovalRejection`, used for
  decisions inside `Approval`-kind steps; `Review`-kind steps keep
  `ReviewAcceptance`/`ReviewRejection`.
- Routes are managed under `/api/projects/{id}/approval-routes`
  (`projects.view`/`projects.update`); workflow start/status lives under
  `/api/documents/{id}/revisions/{id}/approval-workflow` (`reviews.manage`/
  `reviews.view`). Templates appear in the relations menu of the project detail
  page per [ADR-052](ADR-052-relations-menu-detail-navigation.md).
- BR-005/BR-007 are reinterpreted: the approval workflow orchestrates the full
  `Draft → Approved` span (mixed review and approval steps); `Release` remains
  a separate deliberate action requiring `Approved`.

## Consequences

- The Review aggregate stays untouched in responsibility (ADR-045 honored); the
  workflow only orchestrates successive reviews.
- Running workflows are immune to route edits via the step snapshot; the
  resolved assignee list is auditable.
- `Terminate` gives rejection a real terminal outcome where previously every
  rejection silently returned to Draft.
- Deferred: route assignment per document group, step delegation, per-step
  escalation/reminders (ties into the future Notifications context), workflow
  withdrawal by a coordinator, and non-`Revision` subjects (employee, access
  requests) once their aggregates land; the ADR-054 polymorphism is already
  in place.
- The generic `StateMachine<T>` stays unused; workflow progression is
  data-driven (ordered steps), not a static transition table.

## Related decisions

- [ADR-033: Review Aggregate](ADR-033-review-aggregate.md)
- [ADR-045: Review Decision Acts As Approval](ADR-045-review-decision-acts-as-approval.md) — superseded by this decision for routed documents; ad-hoc review semantics are unchanged
- [ADR-047: Audit-Based Digital Signatures](ADR-047-audit-based-digital-signatures.md)
- [ADR-052: Relations Menu and Per-Aggregate Detail Pages](ADR-052-relations-menu-detail-navigation.md)
