# ADR-037: Read-Only Audit Query API

## Context

ADR-034 established the append-only audit trail and deliberately exposed no endpoint, leaving physical access as the only way to inspect records. An ISO 9001 auditor — and any administrator investigating a change — needs to query the trail without database access. The question was who may see it and what operations are allowed.

## Decision

The audit trail is queryable through `GET /api/audit`, with an optional `?subjectId=` filter for "all events about one aggregate" (e.g. a revision). The endpoint is `AdminOnly` and strictly read-only: there are no POST/PATCH/DELETE routes and `AuditRecord` exposes no mutators.

- Results return newest-first and include `EventType`, `SubjectId`, serialized `Payload` and `OccurredAt`.
- No update or delete exists at any layer, consistent with the append-only guarantee in ADR-034.
- Administration permission (not a dedicated `audit.*` scope) gates access, matching the convention that configuration/inspection features sit under the admin role until finer-grained roles exist.

## Consequences

- The audit trail is demonstrable in the UI (`/audit` page) rather than only in the database, satisfying the "records must be retrievable" part of ISO 9001 clause 7.5.3.
- Payload is event JSON, so the API needs no per-event mapping; new event types appear automatically.
- The endpoint surface cannot be used to tamper with history; physical/log tamper-resistance remains an open item per ADR-034.
