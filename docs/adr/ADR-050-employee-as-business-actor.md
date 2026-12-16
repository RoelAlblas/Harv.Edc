# ADR-050: Employee as the Business Actor, Separate from User

## Context

Projects, controlled documents, and revisions each need an owner. The first implementation made `User` (the login account) the owner, which conflates two different concepts: a person in the business and an identity that can authenticate. An owner may not have or need a login, and deactivating or removing a login account must not affect ownership records. Employees are known to the organization independently of whether they can sign in.

## Decision

Introduce `Employee` as the aggregate that represents a business actor. `Employee` is the owner type for `Project`, `ControlledDocument`, and `Revision`. It carries deliberately minimal attributes — `EmployeeNumber` and `Name`; it has no e-mail address or other contact data because it is not a communication channel.

An `Employee` may optionally be linked to a `User` (one-to-one, nullable `UserId`). The link is used to resolve which projects and documents a signed-in user owns, and to navigate from a user detail page to the employee's owned resources.

Employees are managed by administrators through `/api/employees` (AdminOnly). Non-administrative consumers that legitimately need the employee directory — such as owner or reviewer selection — use `GET /api/employees/lookup` under the SelfService policy, which returns only `Id`, `EmployeeNumber`, and `Name`.

## Consequences

- Ownership is decoupled from the authentication lifecycle; an employee can own resources without ever signing in.
- Resolving a user's owned resources takes two steps: find the `Employee` via `EmployeeByUserSpecification`, then query by the employee id.
- The lookup endpoint exposes the employee directory (id, number, name) to every authenticated user; sensitive employee data must not be added to that contract.
- Uniqueness is enforced only on `EmployeeNumber`; `EmployeeIsUniqueAsync` no longer performs an e-mail uniqueness check.
- User detail pages resolve the user's employee to show owned projects; users without a linked employee have no owned resources.
- Related decisions: cross-aggregate references follow [ADR-038](ADR-038-cross-aggregate-references.md), and delete protection is described there as well.

## Current implementation

`src/Harv.Edc.Domain/Employees/Employee.cs` defines the aggregate with `EmployeeNumber`, `Name`, and optional `User`/`UserId`. `/api/employees` exposes create, list, get, update, and delete under the AdminOnly policy, and `GET /api/employees/lookup` serves non-admin consumers. The Blazor `EmployeesClient` offers `LoadPageAsync`, `LookupAsync`, `GetByUserIdAsync`, `GetAsync`, `CreateAsync`, `UpdateAsync`, and `DeleteAsync`; employees are administered at `/employees` with a detail page at `/employees/{id}` listing their owned projects and documents in a relations menu.
