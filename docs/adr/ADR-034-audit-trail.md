# ADR-034: Audit Trail via Domain Events

## Context

BR-008 requires that every status change is recorded in an audit trail, and ISO 9001 clause 7.5 certification expects demonstrable records of who changed controlled documentation and when. The [bounded contexts](../bounded-contexts.md) describe a Compliance context that records domain events as Audit Records. Previously, domain events were dispatched in memory only, several transitions raised no event at all, and nothing persisted an audit record.

## Decision

`AuditRecord` is an append-only entity in the Domain (`Harv.Edc.Domain.Compliance`) owned by the Compliance context. `UnitOfWork.SaveChangesAsync` converts every collected domain event into an `AuditRecord` **before** `SaveChanges`, so the audit rows are persisted in the same transaction as the business change. Atomicity is guaranteed: a business change cannot be committed without its audit records.

### Audit record shape

- `EventType`: the CLR name of the domain event.
- `SubjectId`: the aggregate/entity the event concerns, exposed through the `IAuditedEvent` marker interface (explicit interface implementation keeps it out of the serialized payload).
- `Payload`: the full event serialized as JSON (camelCase, enums as strings) — carries actor IDs (e.g. `StartedById`, `AuthorId`, `ClosedById`, `ActorEmployeeId`) and before/after values such as `FromStatus`/`ToStatus`.
- `OccurredAt`: UTC timestamp.

### Supporting changes

- `Revision` is now an `AggregateRoot` per ADR-002 and raises `RevisionStatusChanged` on every lifecycle transition (including `Reject`, newly added for the In Review → Draft path). Transition methods accept an optional `ActorEmployeeId` so status changes are attributable.
- All existing domain events implement `IAuditedEvent` so their `SubjectId` is captured.
- Audit records have no update or delete path; the entity exposes no mutators. Querying is allowed read-only through an admin-only endpoint (ADR-037). Physical tamper-resistance (e.g. SQL permissions or hashing) is out of scope for now and should be revisited before certification.

## Consequences

- Every domain event is audited once, atomically, with no risk of handlers forgetting to record it.
- Audit queries can filter by `SubjectId` (e.g. all events for a Revision) and `OccurredAt`.
- Event payloads are self-describing JSON; adding new events automatically extends the audit trail.
- Direct `DbContext.SaveChangesAsync` calls that bypass `IUnitOfWork` (e.g. test seeding) do not produce audit records; application code must go through `IUnitOfWork`.
