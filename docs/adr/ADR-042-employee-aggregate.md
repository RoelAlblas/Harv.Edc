# ADR-042: Employee Aggregate as Accountability Identity

## Status

Accepted and implemented.

## Context

The document lifecycle requires attributable actions: a revision has an owner, a review is started by someone, reviewers submit decisions, and comments have authors (ADR-033, ADR-034). `User` is an authentication and authorization identity — an account with credentials, roles, and an activation state — not every person involved in the document process necessarily needs or holds an account, and accountability records must outlive account changes.

## Decision

`Employee` is a separate aggregate root in `Harv.Edc.Domain/Employees` representing a person in the organization:

- **EmployeeNumber** — required business identifier.
- **Name** — required display name.
- **UserId / User** — optional link to a `User` account. An employee may exist without a user (persons who appear as document owners but never sign in), and a user may exist without an employee record.

All lifecycle attribution references `Employee`, not `User`: `ControlledDocument.OwnerId`, `Revision.OwnerId`, `Reviewer.EmployeeId`, `ReviewComment` author, `StartedById`, `ClosedById`, and the `ActorEmployeeId` carried on revision events for the audit trail.

API and UI consequences:

- `/api/employees` CRUD requires the `admin` role — employee records are master data, not self-service.
- `GET /api/employees/lookup` is available to any authenticated user and returns only IDs, numbers, and names, so people pickers (owner selection, reviewer selection) work for non-admin users without exposing employee administration.
- Review actions resolve the caller's `Employee` through their user link; a user without a linked employee can view reviews but cannot start, decide, or comment.

## Consequences

- Accountability is stable across account lifecycle: an audit record naming an employee stays meaningful if the user's account is deactivated or the person leaves.
- Reviewers and owners can be assigned before a user account exists; the link can be added later.
- The split creates two "people" concepts that administrators must keep in sync: deactivating a user does not remove the employee's owner/reviewer assignments.
- Users without an employee link are second-class participants in the document process — deliberate, per the segregation between access identity and organizational identity.

## Related decisions

- [ADR-032: Controlled Document and Revision Aggregates](ADR-032-controlled-document-and-revision-aggregates.md)
- [ADR-033: Review Aggregate](ADR-033-review-aggregate.md)
- [ADR-034: Audit Trail via Domain Events](ADR-034-audit-trail.md)
- [ADR-051: Employee Lookup Endpoint for Non-Admin Pickers](ADR-051-employee-lookup-for-pickers.md)
- [ADR-053: Permission-Based API Authorization](ADR-053-permission-based-api-authorization.md)
