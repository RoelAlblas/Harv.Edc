## Electronic Signature Applied

```text
Application of a digital signature
```

---

## Training Required

```text
A new document version requires user training
```

---

## Training Completed

```text
The user has completed the required training
```

---

## Change Request Submitted

```text
A change request has been submitted
```

---

## Change Request Approved

```text
A change request has been approved
```

---

# Event Catalog

| Event | Category |
|---------|----------|
| Document Created | Document |
| Document Updated | Document |
| Document Archived | Document |
| Revision Created | Revision |
| Revision Updated | Revision |
| Revision Submitted | Revision |
| Revision Released | Revision |
| Revision Obsoleted | Revision |
| Revision Archived | Revision |
| Review Started | Review |
| Reviewer Assigned | Review |
| Review Comment Added | Review |
| Review Comment Resolved | Review |
| Review Completed | Review |
| Review Rejected | Review |
| Approval Requested | Approval |
| Approval Step Assigned | Approval |
| Approval Granted | Approval |
| Approval Rejected | Approval |
| Approval Workflow Completed | Approval |
| Approval Withdrawn | Approval |
| Distribution Created | Distribution |
| Document Delivered | Distribution |
| Receipt Confirmed | Distribution |
| Audit Record Created | Compliance |
| Retention Policy Applied | Compliance |
| Retention Expired | Compliance |
| Access Denied | Security |
| Permission Granted | Security |
| Permission Revoked | Security |
---

# Implemented payload notes

The current implementation records the following on domain events (persisted to
the audit trail as JSON payloads; see ADR-034):

- Lifecycle transitions raise a single `RevisionStatusChanged` event carrying
  `FromStatus`/`ToStatus`, the acting `ActorEmployeeId` and a `Reason`
  (required for release/obsolete/archive/cancel).
- `RevisionUpdated` and `DocumentUpdated` carry before/after values for the
  changed fields.
- `DocumentStatusChanged` carries `FromStatus`/`ToStatus`, an optional `Reason`
  and the acting `ActorEmployeeId` (document withdraw/reactivate).
- Starting a review transitions Draft → InReview without a reason: the review
  itself documents the motivation.

---

# Durable delivery (outbox)

Every domain event collected during `UnitOfWork.SaveChangesAsync` is also
persisted as an `OutboxMessage` row in the same transaction (event type +
serialized payload). Synchronous dispatch marks the row processed; messages
left unprocessed — e.g. because the process crashed between save and dispatch
or a handler failed — are picked up by the `OutboxProcessor` background service
which retries them with a configurable batch size and attempt limit
(`Outbox:IntervalSeconds`/`BatchSize`/`MaxAttempts`, defaults 15s/50/5; disable
via `Outbox:Enabled=false`).
