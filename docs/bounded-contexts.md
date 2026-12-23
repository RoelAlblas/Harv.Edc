# Bounded Contexts

## Overview

The Electronic Document Control (EDC) domain is divided into multiple Bounded Contexts. Each context has its own language, responsibilities, and business rules.

```text
+---------------------+
|      Projects       |
+----------+----------+
           |
           v
+---------------------+
| Document Management |
+----------+----------+
           |
           +------------------+
           |                  |
           v                  v
+----------------+   +----------------+
|     Review     |   |   Distribution |
+--------+-------+   +-------+--------+
         |                   |
         v                   v
+----------------+
|    Approval    |
+----------------+

           |
           v

+----------------+
|   Compliance   |
+----------------+
```

---

# Projects Context

## Purpose

Organize documents within projects.

## Responsibilities

- Project management
- Project metadata
- Customer information
- Project status

## Aggregates

### Project

```text
Project
 ├─ ProjectNumber
 ├─ Name
 ├─ Customer
 └─ Status
```

## Domain Events

```text
ProjectCreated
ProjectArchived
```

---

# Document Management Context

## Purpose

Manage controlled documents and revisions.

## Responsibilities

- Document registration
- Revision management
- Metadata
- Classification

## Aggregates

### ControlledDocument

```text
ControlledDocument
 ├─ DocumentNumber
 ├─ Title
 ├─ Classification
 └─ Revisions
```

### Revision

```text
Revision
 ├─ RevisionNumber
 ├─ Status
 ├─ FileReference
 └─ CreatedDate
```

## Domain Events

```text
DocumentCreated
DocumentUpdated
DocumentStatusChanged
RevisionCreated
RevisionUpdated
RevisionDeleted
RevisionStatusChanged
RevisionSigned
```

## Owned Concepts

```text
Document Number
Revision Number
Document Classification
Document Status
```

---

# Review Context

## Purpose

Conduct substantive reviews.

## Responsibilities

- Review workflows
- Review tasks
- Comment management

## Aggregates

### ReviewProcess

```text
ReviewProcess
 ├─ SubjectType + SubjectId  (polymorphic subject, ADR-054; e.g. Revision)
 ├─ Reviewers
 └─ Status
```

### ReviewComment

```text
ReviewComment
 ├─ Author
 ├─ Text
 └─ Status
```

## Domain Events

```text
ReviewStarted
ReviewCompleted
CommentAdded
CommentClosed
```

## Owned Concepts

```text
Reviewer
Review Comment
Review Status
```

---

# Approval Context

> **Status:** implemented, see
> [ADR-055](adr/ADR-055-approval-routes-and-sequential-workflows.md).

## Purpose

Provide formal approval of documents.

## Responsibilities

- Approval route templates (ordered sign-off sequences per project)
- Approval workflows (per-revision instances that orchestrate reviews and approvals)
- Approval steps
- Decisions

## Aggregates

### ApprovalRoute

```text
ApprovalRoute
 ├─ Scope (ScopeType, ScopeId)  (Project | Global)
 ├─ Name
 └─ Steps (ApprovalRouteStep: kind, completion rule, rejection action, assignees)
```

### ApprovalWorkflow

```text
ApprovalWorkflow
 ├─ SubjectType + SubjectId  (polymorphic subject, ADR-054; e.g. Revision)
 ├─ RouteId
 ├─ Steps (ApprovalWorkflowStep: resolved assignees, status, active Review)
 └─ Status
```

## Domain Events

```text
ApprovalRouteCreated
ApprovalRouteUpdated
ApprovalWorkflowStarted
ApprovalWorkflowStepCompleted
ApprovalWorkflowStepRejected
ApprovalWorkflowCompleted
ApprovalWorkflowRejected
```

## Owned Concepts

```text
Approver
Approval Step
Approval Route
Decision
```

---

# Distribution Context

## Purpose

Distribute released documents.

## Responsibilities

- Distribution lists
- Recipients
- Receipt confirmations

## Aggregates

### DistributionPackage

```text
DistributionPackage
 ├─ Documents
 ├─ Recipients
 └─ DistributionDate
```

### Receipt

```text
Receipt
 ├─ Recipient
 ├─ ReceivedAt
 └─ Confirmed
```

## Domain Events

```text
DistributionCreated
DocumentDelivered
ReceiptConfirmed
```

## Owned Concepts

```text
Recipient
Distribution List
Receipt
```

---

# Compliance Context

## Purpose

Auditability and regulatory compliance.

## Responsibilities

- Audit trails
- Retention periods
- History

## Aggregates

### AuditRecord

```text
AuditRecord
 ├─ Timestamp
 ├─ User
 ├─ Event
 └─ Details
```

### RetentionPolicy

```text
RetentionPolicy
 ├─ Classification
 ├─ RetentionPeriod
 └─ ArchiveRules
```

## Domain Events

```text
AuditRecordCreated
RetentionPolicyUpdated
DocumentRetentionExpired
```

## Owned Concepts

```text
Audit Trail
Retention Policy
Regulatory Requirement
```

---

# Context Relationships

## Document Management -> Review

```text
RevisionCreated
    ↓
Review Started
```

Document Management provides a Revision to the Review context.

---

## Approval -> Review

```text
ApprovalWorkflowStarted / StepActivated
    ↓
ReviewStarted
```

Each active Approval Step materializes as a Review; the Approval context
orchestrates the sequence of reviews and approvals (ADR-055).

---

## Approval -> Distribution

```text
ApprovalGranted
    ↓
RevisionStatusChanged (→ Released)
    ↓
DistributionCreated
```

Only released revisions may be distributed, and only while the owning document
is not withdrawn (`DistributionPolicy`).

---

## All Contexts -> Compliance

```text
Any Domain Event
      ↓
Audit Record
```

Compliance records events from all contexts.

---

# Context Ownership Matrix

| Concept | Owner Context |
|----------|----------|
| Project | Projects |
| Controlled Document | Document Management |
| Revision | Document Management |
| Review | Review |
| Review Comment | Review |
| Approval Workflow | Approval |
| Approval Step | Approval |
| Distribution Package | Distribution |
| Recipient | Distribution |
| Audit Record | Compliance |
| Retention Policy | Compliance |

---

# Future Contexts

These contexts may be added later:

## Notifications

```text
Email
Reminder
Subscription
```

## Organizations

```text
Company
Department
Team
```

## Identity & Access

```text
User
Role
Permission
Group
```

## Electronic Signatures

```text
Signature
Certificate
Validation
```

## Change Management

```text
ChangeRequest
ImpactAssessment
ChangeApproval
```