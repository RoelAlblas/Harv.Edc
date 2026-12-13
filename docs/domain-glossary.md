# Domain Glossary

## Purpose

This document defines the Ubiquitous Language of the Electronic Document Control (EDC) domain. Business stakeholders, analysts, developers, and testers use these terms consistently.

---

# Core Concepts

## Controlled Document

A document under formal control whose changes, reviews, approvals, and distribution are recorded.

### Examples

- P&ID
- Procedure
- Work instruction
- Manual
- Specification
- Contract
- Drawing package

---

## Revision

A specific version of a Controlled Document.

A Revision contains the document's content at a specific point in time.

### Examples

- A
- B
- C
- 0
- 1
- 2

### Rules

- A Revision always belongs to exactly one Controlled Document.
- A Revision cannot be modified after it has been Released.

---

## Revision Status

The current status of a Revision.

### Possible Values

| Status | Description |
|----------|-------------|
| Draft | In progress |
| Cancelled | Cancelled; the Revision and audit trail are retained |
| In Review | Under review |
| Approved | Approved |
| Released | Officially published |
| Obsolete | Replaced by a newer Revision |
| Archived | Archived |

---

## Review

The process of substantively reviewing a Revision.

### Purpose

Verify that the content is correct, complete, and usable.

---

## Reviewer

A person who conducts a Review.

### Responsibilities

- Review content
- Add comments
- Accept or reject a Review

---

## Review Comment

A comment added during a Review.

### Attributes

- Author
- Date
- Text
- Status

### Status

- Open
- Accepted
- Rejected
- Closed

---

## Approval

Formal approval of a Revision.

### Rules

- Approval may only take place after a successful Review.
- All required Approval Steps must be completed.

---

## Approver

A person authorized to grant an Approval.

---

## Approval Workflow

The defined route that determines which Approvers must approve a Revision.

### Examples

#### Sequential

```text
Lead Engineer
    ↓
Project Manager
    ↓
Quality Manager