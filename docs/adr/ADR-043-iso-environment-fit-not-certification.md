# ADR-043: ISO Environment Fit Without Certification Ambition

## Context

Harv.Edc is an electronic document control system used inside organizations that run ISO-managed quality processes (ISO 9001 clause 7.5 "documented information" and similar regimes). A decision was needed on how far the application's compliance machinery should go: does it aim to be a certifiable/regulated system (ISO 13485, FDA 21 CFR Part 11), or does it only need to fit inside a customer's ISO-managed processes?

Certification-grade requirements — e-signatures with re-authentication, formal approval workflows with distinct sign-off steps, validated audit-trail tamper-evidence — carry significant implementation and maintenance cost and would shape every lifecycle feature.

## Decision

The application targets **environment fit, not certification**. It must give an ISO-managed organization the records and controls its procedures assume — identified documents, controlled revisions, review and approval evidence, an attributable audit trail, retention of history — but it does not implement certification-grade controls itself.

Concretely:

- Required: identifiable controlled documents, lifecycle state machine (Draft → In Review → Approved → Released → Obsolete/Archived/Cancelled), review-based approval, append-only attributable audit trail, retention of all records (ADR-003).
- Allowed to stay procedural: retention scheduling, watermarking printed copies, periodic review cycles — the customer's ISO procedures may cover these instead of the software.
- Out of scope unless the ambition changes: e-signature re-authentication, dual-control approval steps, and other ISO 13485 / 21 CFR Part 11 mechanisms.

## Consequences

- `docs/TODO.md` prioritizes environment-fit items (file storage, change reasons, before/after audit payloads, distribution records) over certification-grade items; the e-signature item is explicitly marked out of scope.
- A formal Approval Workflow aggregate (BR-005/BR-007 in `document-lifecycle.md`) is optional: a completed Review already constitutes recorded approval with actor and timestamp, which is sufficient evidence for ISO 9001 purposes.
- If a future customer requires certification-grade controls, this ADR must be revisited; the audit-trail and lifecycle foundations are designed to allow hardening later.
