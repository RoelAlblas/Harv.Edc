# ADR-045: Review Decision Acts As Approval

## Context

[bounded-contexts](../bounded-contexts.md) describes a separate Approval
context (`ApprovalWorkflow` + `ApprovalStep`, BR-005/BR-007) for formal
sign-off after review. Implementing it would add an aggregate, a workflow
engine, notifications, and a second decision step on top of the existing
review.

## Decision

For the current scope, the review decision **is** the approval: when all
reviewers complete a review without open comments,
`SubmitReviewDecisionHandler` transitions the `Review` to `Completed` and calls
`Revision.Approve()` directly. A separate approval step is not modelled.

## Consequences

- BR-005 and BR-007 are satisfied by construction: the only path to `Approved`
  is a completed review, and open review comments block completion (BR-006).
- Documents the organization treats as requiring two distinct sign-offs must
  model that procedurally (e.g. assign a dedicated approver as a reviewer) for
  now.
- If a real approval workflow becomes necessary (multiple sequential
  approvers, delegation, due dates), introduce the Approval context as a new
  aggregate that takes `Approved` revisions to `Released` — do not overload
  the Review aggregate.
