# ADR-038: Employee Lookup Endpoint for Non-Admin Pickers

## Context

The review UI and revision owner selection need an employee picker: assigning reviewers, assigning a revision owner. The existing employee list endpoint sits behind the `AdminOnly` policy, but reviewers/owners are chosen by regular document controllers who are not administrators. Widening `employees.view` for everyone would expose full employee administration data.

## Decision

A dedicated lookup slice `GET /api/employees/lookup` is exposed under the `SelfService` policy (any authenticated user). It returns a deliberately narrow shape — `Id`, `Name`, `EmployeeNumber` — sufficient for pickers and nothing more.

- The lookup is a separate slice (`LookupEmployees`), not a relaxed version of the admin list; admin endpoints keep their `AdminOnly` policy.
- Authorization decisions elsewhere still rely on permissions, never on this list; the endpoint leaks no more than what a review result already reveals (reviewer names are shown to anyone with `reviews.view`).

## Consequences

- Non-admin users can assign reviewers and owners without admin rights.
- Employee administration remains fully behind `AdminOnly`; the lookup is the only non-admin read surface for employees.
- If employee data sensitivity increases, the lookup can be narrowed (e.g. only active users) without touching admin endpoints.
