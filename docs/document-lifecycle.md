# Document Lifecycle

## Purpose

This document describes the lifecycle of a Controlled Document in the Electronic Document Control (EDC) system.

The lifecycle defines how a document progresses from creation to archival and which business rules apply to each status.

---

# Lifecycle Overview

```text
Draft ─────┬──> In Review ──> Rejected (editable like Draft)
           │       │
           │       ▼
           │    Approved
           │       │
           │       ▼
           │    Released
           │       │
           │       ▼
           │    Obsolete
           │       │
           │       ▼
           │    Archived
           │
           └──> Cancelled (terminal)
```

---

# States

## Draft

### Description

The Revision is being authored or modified.

### Allowed Actions

- Edit metadata
- Upload files
- Cancel the draft Revision
- Start a Review

### Not Allowed

- Release
- Distribution

### Exit Criteria

- Review is started
- Cancellation is requested; the Revision is retained in the audit trail

---

## Cancelled

### Description

The Draft Revision has been cancelled and is retained for audit and traceability.

### Allowed Actions

- View
- Audit

### Not Allowed

- Edit
- Start a Review
- Approve or release

Cancelled is a terminal status; the Revision cannot be reactivated.

---

## Rejected

### Description

The Review (or an Approval Workflow step) rejected the Revision. Unlike
`Cancelled`, rejection is part of the rework loop: the Revision keeps its
rejected marker but otherwise behaves like `Draft`.

### Allowed Actions

- Edit metadata
- Upload files
- Cancel the Revision
- Start a Review or Approval Workflow (rework loop until approved)

### Not Allowed

- Release
- Distribution

### Exit Criteria

- A new Review or Approval Workflow is started (→ In Review)
- Cancellation is requested (→ Cancelled)

---

## In Review

### Description

The Revision is reviewed by one or more Reviewers. A Review can carry an optional `DueDate` (basis for future reminders/escalation). Review comments support an optional `Anchor` (page/section in the document) and threading via `ParentCommentId`.

### Allowed Actions

- Add comments
- Respond to comments
- Accept the Review
- Reject the Review

### Not Allowed

- Release
- Distribution

### Exit Criteria

All required Reviews are complete.

### Next States

```text
Approved
Draft
```

---

## Approved

### Description

The Revision has been substantively approved and is ready for publication.
When an Approval Route applies, `Approved` is reached only after every
Approval Step of the running Approval Workflow completed (ADR-055).

### Allowed Actions

- Release

### Not Allowed

- Modify document content

### Exit Criteria

A release request is issued.

---

## Released

### Description

The Revision has been officially published and is operationally active.

### Allowed Actions

- Distribution
- View
- Download

### Not Allowed

- Modify content
- Delete

### Exit Criteria

A new Revision is Released.

---

## Obsolete

### Description

The Revision has been replaced by a newer Released Revision.

### Allowed Actions

- View
- Download
- Audit

### Not Allowed

- Edit
- Release again

### Exit Criteria

The Retention Policy end date has been reached.

---

## Archived

### Description

The Revision has been permanently archived.

### Allowed Actions

- View historical records
- Audit

### Not Allowed

- Modify
- Reactivate

---

# State Transitions

## Draft → In Review

### Trigger

Review Started, or Approval Workflow Started (ADR-055)

### Preconditions

- At least one file is present
- Required metadata is complete

---

## Draft → Cancelled

### Trigger

Cancellation Requested

### Preconditions

- The Revision is in Draft

### Result

The Revision and its audit trail are retained; no physical deletion takes place.

---

## In Review → Rejected

### Trigger

Review Rejected

### Reason

Reviewers have substantive comments that must be addressed first. Inside an
Approval Workflow this transition only occurs when the rejected step's
rejection action is `ReturnForRevision` (ADR-055).

### Result

A Rejected Revision is distinguishable from a fresh Draft but behaves like
one: it can be edited, cancelled, and submitted for review again — the
rework loop repeats until the Revision is approved (or cancelled).

---

## In Review → Cancelled

### Trigger

Approval Step Rejected with rejection action `Terminate`, or Cancellation Requested

### Result

The Revision and its audit trail are retained; no physical deletion takes
place. Unlike `ReturnForRevision`, termination is definitive.

---

## In Review → Approved

### Trigger

Review Completed, or the final step of an Approval Workflow completed (ADR-055)

### Preconditions

- All required Reviews are complete
- All required Approval Steps are complete
- No Review Comments remain open

---

## Approved → Released

### Trigger

Release Requested

### Preconditions

- A file reference is present on the Revision (enforced by the domain)
- A change reason is supplied and stored in the audit trail

---

## Released → Obsolete

### Trigger

New Revision Released

### Preconditions

- The new Revision has reached Released status

### Result

The previous Released Revision automatically becomes Obsolete.

---

## Obsolete → Archived

### Trigger

Retention Expired

### Preconditions

- The retention period has expired

### Implementation

`ControlledDocument.RetentionDays` configures the retention period per document. The `RetentionSweepService` (hosted service, `Retention:SweepIntervalHours`, default 24h) automatically archives obsolete revisions once `ObsoletedDate + RetentionDays` has elapsed, with reason "Retention period elapsed". Manual archiving remains possible.

---

# Document-level Status and Properties

## Document status

A Controlled Document itself has a status, independent of its revisions:

- **Active** (default) — normal operation.
- **Withdrawn** — the document is pulled from use; new revisions cannot be added. Withdraw and reactivate are exposed as `POST /api/documents/{id}/withdraw` and `/reactivate` (both accept an optional `Reason` and require `documents.update`). Transitions raise a `DocumentStatusChanged` audit event.

## Classification

`Classification` is a controlled value list (`DocumentClassifications`), exposed via `GET /api/documents/classifications` and enforced by both the validators and the domain.

## Next review date

`NextReviewDate` (patchable via the documents endpoint) supports the periodic review cycle required by ISO 9001 document control.

## Supersedes chain

When a revision is released, the previously released revision becomes Obsolete and receives an `ObsoletedDate`. The new revision's `ReplacesRevisionId` points at the revision it supersedes, making the replacement chain explicit.

---

# Business Rules

## BR-001

A Controlled Document must contain at least one Revision.

---

## BR-002

A Revision is always in exactly one status.

---

## BR-003

A Released Revision is immutable.

Users may no longer make substantive changes.

---

## BR-004

Only one Released Revision may be active per Controlled Document.

### Example

```text
Document
 ├─ Revision A (Obsolete)
 ├─ Revision B (Obsolete)
 └─ Revision C (Released)
```

---

## BR-005

An Approval Workflow can only be started for a Draft or Rejected Revision.

Starting the workflow transitions the Revision to In Review; the workflow's
ordered steps then orchestrate the path to Approved (ADR-055).

---

## BR-006

A Revision with open Review Comments cannot be approved.

---

## BR-007

All required Approval Steps must be completed successfully before a Revision can be Approved.

---

## BR-008

Every status change is recorded in the Audit Trail. Every lifecycle transition (release, obsolete, archive, cancel) requires a reason, which is stored on the audit record. Forward changes to released content additionally record the before/after values.

---

## BR-009

A Released Revision cannot return directly to Draft.

### Correct Flow

```text
Released
    ↓
New Draft Revision
    ↓
Review
    ↓
Approval
    ↓
Release
```

---

## BR-010

All distributions must always refer to a specific Revision.

They must never refer to a Document without a revision number.

---

## BR-011

A Controlled Document or Revision is never permanently deleted through normal business operations. A request to remove a Draft Revision changes its status to `Cancelled`; the Revision and its audit trail are retained.

---

# Lifecycle Events

## Document Created

A new Controlled Document has been created.

---

## Revision Created

A new Revision has been added.

---

## Review Started

The Review process has started.

---

## Comment Added

A Review Comment has been added.

---

## Review Rejected

The Review was rejected.

---

## Review Completed

The Review was completed successfully.

---

## Approval Requested

The Approval process has started.

---

## Approval Granted

The Approval Step has been completed successfully.

---

## Approval Rejected

The Approval Step was rejected.

---

## Revision Released

The Revision has been officially released.

---

## Revision Obsoleted

The Revision has been replaced by a newer version.

---

## Revision Archived

The Revision has been archived.

---

# Example Scenario

```text
Controlled Document
    │
    ▼
Revision A
    │
    ▼
Draft
    │
    ▼
In Review
    │
    ▼
Approved
    │
    ▼
Released
    │
    ▼
Obsolete
```

Later:

```text
Revision B
    │
    ▼
Draft
    │
    ▼
In Review
    │
    ▼
Approved
    │
    ▼
Released
```

This automatically results in:

```text
Revision A → Obsolete
```

and

```text
Revision B → Released
```

---

# Future Extensions

Possible future lifecycle states:

```text
Superseded
Withdrawn
Pending Approval
Pending Distribution
```

These are currently out of scope for version 1.
