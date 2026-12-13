# Template TODO

This list distinguishes template examples from production-ready capabilities. Items are not complete until implementation, documentation, and relevant tests are in place.

## First: user and access management

- [x] Define administrator and self-service authorization rules and test allowed and denied access. See `docs/authorization.md` for the read-only self-service boundary and remaining policy decisions.
- [x] Complete user, permission, and user-role API behavior, including duplicate and missing-reference errors. User deletion remains unexposed; see `docs/administration-api.md` for deactivation and retention requirements.
- [x] Complete and accessibility-test the administrator UI. Initial users, roles, permissions, and assignment grids and forms are available with English/Dutch labels and API error states; component-provided grid controls still need localization review.
- [x] Add server-side paging, sorting, and search for administration lists. Follow-up: dropdown lookups for assignments still load all records; consider an autocomplete.
- [ ] Decide whether and how stored permissions are enforced; currently the API uses an administrator role policy rather than permission-based policies.
- [ ] Establish a secure first-administrator provisioning and recovery procedure, and guard against accidental loss of administrative access.
- [ ] Define user deactivation, role-change and session-revocation behavior; JWT role claims remain valid until expiry.
- [ ] Test CRUD, validation, authorization, duplicate and missing records, and relationship constraints against SQL Server.

## Before public deployment

- [ ] Add login-link abuse controls, rate limiting, monitoring and incident response; verify behavior behind the IIS proxy.
- [ ] Add CI for restore, build, tests, dependency auditing and publish verification; document repeatable IIS deployment and rollback.
- [ ] Add SQL Server integration tests for migrations, constraints, transactions, and concurrent token exchange; document and exercise backup and restore.
- [ ] Add health/readiness checks, structured logging, request correlation, monitoring and alerts without logging secrets or login tokens.
- [ ] Document and verify production HTTPS, proxy configuration, secret storage and rotation, security headers, and dependency updates.

## Reusable template improvements

- [ ] Add a root README with prerequisites, setup, first run, project renaming, and deployment links; evaluate packaging as a `dotnet new` template.
- [ ] Separate generic template infrastructure from EDC-specific examples and document how to replace example features.
- [ ] Establish API versioning and compatibility conventions; add pagination, sorting and optimistic concurrency examples where appropriate.
- [ ] Add a small end-to-end authenticated CRUD example using the existing entities.
- [ ] Consider durable event delivery with an outbox and retries only where required; introduce audit trails according to business and regulatory needs.
- [ ] Review ADRs against implementation, fix the stale migration description in ADR-007, and resolve duplicate ADR numbers and references safely.
